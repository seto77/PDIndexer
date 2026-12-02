using Crystallography;
using MemoryPack;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace PDIndexer;

/// <summary>261201Cl 追加: エネルギー分散 (nxs) の検出器 1 つの設定。検出器の番号 (Channel) で保存し、ファイルに無い検出器の値も残す</summary>
[MemoryPackable]
public partial class EdxDetectorSetting
{
    public int Channel;
    public bool Valid = true;
    /// <summary>E (eV) = EGC[0] + EGC[1]·n + EGC[2]·n²。表示単位によらず eV 基準</summary>
    public double[] EGC = [0, 66.6, 0];
    /// <summary>較正履歴のファイルでの番号 (dN の N)。0 は、まだ選んでいない</summary>
    public int HistoryNumber;
}

/// <summary>261201Cl 追加: nxs の読み込みの設定 (レジストリに 1 つの値として保存する。FileProperty は旧い保存値を読むために変えない)</summary>
[MemoryPackable]
public partial class EdxSettings
{
    public EdxDetectorSetting[] Detectors = [];
    public bool CutoffEnabled;
    public double Cutoff = 10000;
    /// <summary>較正履歴のファイルと、最後に選んだ見出し (較正の値そのものは Detectors に入る)</summary>
    public string CalibrationPath = "", CalibrationHeading = "";
}

/// <summary>261201Cl 追加: エネルギー分散データの読み込みの計算部分 (画面に依存しない)</summary>
internal static class EdxReader
{
    /// <summary>eV の値を、選んだエネルギーの単位の数値にするための除数</summary>
    internal static double UnitDivisor(EnergyUnitEnum unit) => unit switch
    {
        EnergyUnitEnum.KeV => 1E3,
        EnergyUnitEnum.MeV => 1E6,
        _ => 1,
    };

    /// <summary>番号の付いていない検出器の設定に使う番号の始まり。Unnumbered + 並びの順は、旧い設定から移したもの。パスから作る番号 (ChannelOf) は、その後</summary>
    internal const int Unnumbered = 100000;
    /// <summary>番号の付いていない検出器の、パスから作る番号 (FNV-1a の下 24 ビット)</summary>
    internal static int ChannelOf(string path)
    {
        uint h = 2166136261;
        foreach (var c in path)
            h = (h ^ c) * 16777619;
        return Unnumbered + 1000 + (int)(h & 0xFFFFFF);
    }

    /// <summary>全フレームの和 (int のままでは桁あふれするので long)</summary>
    internal static long[] SumFrames(int[,] data)
    {
        var sum = new long[data.GetLength(1)];
        for (int j = 0; j < data.GetLength(0); j++)
            for (int i = 0; i < sum.Length; i++)
                sum[i] += data[j, i];
        return sum;
    }

    /// <summary>チャンネルごとの強度から点列を作る。エネルギー (eV) の正の点だけを採り、閾値 (eV) より上を残し、残った最後の 1 点を除いてから (従来どおり)、単位を換算する</summary>
    internal static List<PointD> MakePoints(long[] counts, double[] egc, bool cutoff, double cutoffEv, EnergyUnitEnum unit)
    {
        double a0 = egc[0], a1 = egc[1], a2 = egc[2], divisor = UnitDivisor(unit);
        var pts = new List<PointD>(counts.Length);
        for (int n = 0; n < counts.Length; n++)
        {
            var e = a0 + a1 * n + a2 * n * n;
            if (e > 0 && double.IsFinite(e) && (!cutoff || e > cutoffEv))
                pts.Add(new PointD(e / divisor, counts[n]));
        }
        if (pts.Count > 0) pts.RemoveAt(pts.Count - 1);
        return pts;
    }

    /// <summary>検出器のヒストグラムを、検出器の番号 (パスの channelNN) の順に返す。番号の付いたものがあれば、それだけを使う (ほかの装置の histogram は使わない)。
    /// 番号の付いたものが 1 つも無いファイルでは、パスから作った番号 (Unnumbered より上) にする (番号の付いた検出器や、別の検出器の係数と混ぜない)。番号が重複する・読めない形のものがあるときは、黙って別の検出器に割り当てずに例外にする</summary>
    internal static (int Channel, HDF.H5DatasetAdv Dataset)[] FindHistograms(HDF nxs)
    {
        static bool readable(HDF.H5DatasetAdv d) => d.DataType == typeof(int) && d.Space.Dimensions.Length == 2 && d.Space.Dimensions.All(n => n > 0);
        var datasets = nxs.Datasets.Where(e => e.Path.EndsWith("/histogram")).ToArray();
        var numbered = datasets.Select(e => (Match: Regex.Match(e.Path, @"/channel(\d+)/histogram$"), Dataset: e)).Where(t => t.Match.Success)
            .Select(t => (Channel: int.TryParse(t.Match.Groups[1].Value, out var n) ? n : -1, t.Dataset)).Where(t => t.Channel >= 0).OrderBy(t => t.Channel).ToArray();
        if (numbered.Length == 0)
            //return [.. datasets.Where(readable).Select((e, i) => (i, e))]; // 261201Cl 変更前: 番号の付いた ch00 などの係数が使われ、書き換わった
            return [.. datasets.Where(readable).Select(e => (ChannelOf(e.Path), e))]; // 261201Cl 変更
        // 番号の付いた histogram を持つ装置が複数あるときは、xspress3 だけを使う (ほかの装置の番号と混ぜない)
        static string device((int, HDF.H5DatasetAdv Dataset) t) => t.Dataset.Path[..t.Dataset.Path.LastIndexOf("/channel", System.StringComparison.Ordinal)];
        var devices = numbered.Select(device).Distinct().ToArray();
        if (devices.Length > 1)
        {
            var main = devices.Where(d => d.Contains("xspress3")).ToArray();
            if (main.Length != 1)
                throw new System.IO.InvalidDataException($"More than one device has detectors: {string.Join(", ", devices)}");
            numbered = [.. numbered.Where(t => device(t) == main[0])];
        }
        foreach (var (channel, d) in numbered)
        {
            if (!readable(d))
                throw new System.IO.InvalidDataException($"{d.Path}: {d.DataType?.Name} [{string.Join(", ", d.Space.Dimensions)}] is not supported.");
            if (numbered.Count(t => t.Channel == channel) > 1)
                throw new System.IO.InvalidDataException($"Detector number {channel} appears more than once: {string.Join(", ", numbered.Where(t => t.Channel == channel).Select(t => t.Dataset.Path))}");
        }
        return numbered;
    }

    /// <summary>既知の壊れた既定値 [0, 0, 66.6, 0] (4 要素) を [0, 66.6, 0] に直す。ほかの値は変えない</summary>
    internal static double[] RepairEGC(double[] egc)
        => egc is [0, 0, 66.6, 0] ? [0, 66.6, 0] : egc is { Length: 3 } && egc.All(double.IsFinite) ? egc : [0, 66.6, 0];
}

using Crystallography;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;

namespace PDIndexer;

/// <summary>261201Cl 追加 (試作): 粉末回折線の位置と強度の符号 (データベース cdb4 の lineD・lineI と同じ。仕様は ReciPro への便り r4)。
/// 位置: d = 0.05 nm × exp(符号 / 9000)、d の大きい順。強度: m|F|²d² を登録の最大で割った値 = 1.04^(−符号)。LP を含まないので、どの波長でも使える。
/// cdb4 を読めるようになったら、作る部分 (Make・MakeAll) は要らなくなる</summary>
internal static class PowderLines
{
    public const double D0 = 0.05, Step = 9000;
    private const double MinD = 0.08, Band = 0.35, Ratio = 1.04;

    /// <summary>強度の符号 → 相対値</summary>
    public static readonly float[] Strength = [.. Enumerable.Range(0, 256).Select(i => (float)Math.Pow(Ratio, -i))];

    public static double Code(double d) => Math.Log(d / D0) * Step;
    public static double Spacing(double code) => D0 * Math.Exp(code / Step);

    /// <summary>構造から計算する。d ≥ 0.8 Å を半オクターブの帯に分け、帯ごとに強い順に 12 本 (最強の 0.2 % 未満の線は、帯の強い 4 本まで)。計算できなければ null</summary>
    public static (ushort[] D, byte[] I) Make(Crystal2 c2)
    {
        if (c2?.atoms == null || c2.atoms.Count == 0) return (null, null);
        try { return Make(Crystal2.GetCrystal(c2)); }
        catch { return (null, null); }
    }

    /// <summary>c の面の一覧は、計算したものに替わる</summary>
    public static (ushort[] D, byte[] I) Make(Crystal c)
    {
        try
        {
            c.SetPlanes(1000, MinD, true, true, false, true, HorizontalAxis.d, 1e-9, 0.154);
            c.SetPeakIntensity(WaveSource.Xray, WaveColor.FlatWhite, 0.154, null); // RawIntensity = m|F|²d²/V²
            var sums = new Dictionary<ushort, double>();
            foreach (var p in c.Plane)
                if (p.RawIntensity > 0 && double.IsFinite(p.RawIntensity) && p.d >= MinD)
                {
                    var code = (ushort)Math.Clamp(Math.Round(Code(p.d)), 0, 65535);
                    sums[code] = sums.GetValueOrDefault(code) + p.RawIntensity;
                }
            if (sums.Count == 0) return (null, null);
            var max = sums.Values.Max();
            var kept = sums.GroupBy(z => (int)Math.Floor(Math.Log(Spacing(z.Key)) / Band))
                .SelectMany(g => g.OrderByDescending(z => z.Value).ThenByDescending(z => z.Key).Take(12).Where((z, i) => z.Value >= 0.002 * max || i < 4 && z.Value > 1e-9 * max))
                .OrderByDescending(z => z.Key).ToArray();
            return ([.. kept.Select(z => z.Key)], [.. kept.Select(z => (byte)Math.Clamp(Math.Round(-Math.Log(z.Value / max) / Math.Log(Ratio)), 0, 255))]);
        }
        catch { return (null, null); }
    }

    /// <summary>登録の線として使えるか (長さが揃い、多すぎず、d の大きい順)</summary>
    public static bool Valid(ushort[] d, byte[] intensity)
    {
        if (d == null || intensity == null || d.Length == 0 || d.Length != intensity.Length || d.Length > 1000) return false;
        for (int j = 1; j < d.Length; j++)
            if (d[j] >= d[j - 1]) return false;
        return true;
    }

    #region cdb4 ができるまでの代用: 全件を計算して、一時フォルダーに置く
    private static string CachePath => Path.Combine(Path.GetTempPath(), "PDIndexer_PhaseFinder_lines.tmp");

    /// <summary>全件の線 (AMCSD で 30〜45 秒)。同じデータベースなら、2 回目からは一時フォルダーの控えを読む</summary>
    public static (ushort[] D, byte[] I)[] MakeAll(byte[][] data, IProgress<double> progress, CancellationToken token)
    {
        var hash = SHA256.HashData(data.SelectMany(b => SHA256.HashData(b ?? [])).Concat(BitConverter.GetBytes(1)).ToArray()); // 最後の 1 は規則の版
        try
        {
            using var r = new BinaryReader(new MemoryStream(File.ReadAllBytes(CachePath)));
            if (r.ReadBytes(32).AsSpan().SequenceEqual(hash) && r.ReadInt32() == data.Length)
            {
                var read = new (ushort[] D, byte[] I)[data.Length];
                for (int i = 0; i < read.Length; i++)
                {
                    int n = r.ReadByte();
                    if (n == 0) continue;
                    read[i] = (System.Runtime.InteropServices.MemoryMarshal.Cast<byte, ushort>(r.ReadBytes(2 * n)).ToArray(), r.ReadBytes(n));
                    if (!Valid(read[i].D, read[i].I)) throw new InvalidDataException(); // 途中で切れている
                }
                return read;
            }
        }
        catch { } // 無い・壊れている・違うデータベース: 作り直す
        var lines = new (ushort[] D, byte[] I)[data.Length];
        int done = 0;
        Parallel.For(0, data.Length, new ParallelOptions { CancellationToken = token }, i =>
        {
            lines[i] = Make(Crystal2.Deserialize(data[i]));
            if (Interlocked.Increment(ref done) % 100 == 0) progress?.Report((double)done / data.Length);
        });
        token.ThrowIfCancellationRequested();
        try
        {
            var ms = new MemoryStream();
            var w = new BinaryWriter(ms);
            w.Write(hash);
            w.Write(lines.Length);
            foreach (var (d, s) in lines)
            {
                w.Write((byte)(d?.Length ?? 0));
                if (d == null) continue;
                w.Write(System.Runtime.InteropServices.MemoryMarshal.AsBytes(d.AsSpan()));
                w.Write(s);
            }
            w.Flush();
            var temp = $"{CachePath}{Environment.ProcessId}";
            File.WriteAllBytes(temp, ms.ToArray());
            File.Move(temp, CachePath, true);
        }
        catch { } // 控えを置けなくても、検索はできる
        return lines;
    }
    #endregion
}

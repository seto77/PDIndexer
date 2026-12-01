using Crystallography;
using System;
using System.Collections.Generic;
using System.Linq;

namespace PDIndexer;

/// <summary>261201Cl 追加 (試作): ピークの自動検出と、拾った位置の頂点への吸着 (画面に依存しない。強度はリニア)</summary>
internal static class PeakDetector
{
    /// <summary>強い順に最大 max 本の位置 (横軸の値) を返す</summary>
    public static double[] Detect(PointD[] pt, int max, double sigma)
    {
        if (pt.Length < 11) return [];
        var (net, noise) = Net([.. pt.Select(p => p.Y)]);

        var peaks = new List<(int I, double H)>();
        for (int i = 3; i < net.Length - 3; i++)
            if (net[i] > sigma * noise[i] && net[i] > net[i + 1] && net[i] >= net[i - 1] && net[i] >= net[i - 2] && net[i] >= net[i + 2] && net[i] >= net[i - 3] && net[i] >= net[i + 3])
                peaks.Add((i, net[i]));
        if (peaks.Count == 0) return [];
        var top = peaks.Max(p => p.H);
        var kept = new List<(int I, double H)>();
        foreach (var p in peaks.Where(p => p.H > top * 0.01).OrderByDescending(p => p.H))
        {
            // 強いピークとの間に、低い方の 85 % より深い谷が無ければ、肩・雑音とみなす
            if (kept.All(k => Enumerable.Range(Math.Min(k.I, p.I), Math.Abs(k.I - p.I) + 1).Min(i => net[i]) < 0.85 * p.H)) kept.Add(p);
            if (kept.Count == max) break;
        }
        return [.. kept.Select(p => Vertex(pt, p.I))];
    }

    /// <summary>背景 (SNIP) を除いた強度と、点ごとの雑音</summary>
    public static (double[] Net, double[] Noise) Net(double[] raw)
    {
        var y = Smooth(raw);
        // 背景 (SNIP): 窓は全点数の 1/40 (最小 12 点)
        var low = Math.Min(0, y.Min()); // 背景を引いた後などの負の強度は、底上げして扱う
        var v = y.Select(a => Math.Log(Math.Log(Math.Sqrt(a - low + 1) + 1) + 1)).ToArray();
        var w = new double[v.Length];
        for (int m = Math.Max(12, y.Length / 40); m >= 1; m--)
        {
            v.CopyTo(w, 0);
            for (int i = m; i < v.Length - m; i++)
                w[i] = Math.Min(v[i], (v[i - m] + v[i + m]) / 2);
            (v, w) = (w, v);
        }
        var net = y.Select((a, i) => { var t = Math.Exp(Math.Exp(v[i]) - 1) - 1; return a - low - (t * t - 1); }).ToArray();
        // 雑音: 2 階差分 (強いピークの裾の傾きを雑音とみなさないように) の中央値から。低角側など背景の高い所は雑音も大きいので、区間ごとに求める
        var diff = Enumerable.Range(1, y.Length - 2).Select(i => Math.Abs(raw[i - 1] - 2 * raw[i] + raw[i + 1]) / Math.Sqrt(6)).ToArray();
        int block = Math.Clamp(diff.Length / 20, 20, 200);
        var noises = diff.Chunk(block).Select(c => { Array.Sort(c); return Math.Max(c[c.Length / 2] is > 0 and var m ? m / 0.6745 : c.Average() / 0.8, 1e-12); }).ToArray();
        return (net, [.. Enumerable.Range(0, raw.Length).Select(i => noises[Math.Min(i / block, noises.Length - 1)])]);
    }

    /// <summary>x から ±range の中で一番高い点に吸着する (頂点は 3 点の放物線)</summary>
    public static double Snap(PointD[] pt, double x, double range)
    {
        int best = -1;
        for (int i = 0; i < pt.Length; i++)
            if (Math.Abs(pt[i].X - x) <= range && (best < 0 || pt[i].Y > pt[best].Y)) best = i;
        return best < 0 ? x : Vertex(pt, best);
    }

    private static double Vertex(PointD[] pt, int i)
    {// 3 点を通る放物線の頂点 (間隔が等しくなくてもよい)
        if (i < 1 || i >= pt.Length - 1) return pt[i].X;
        double u = pt[i - 1].X - pt[i].X, v = pt[i + 1].X - pt[i].X, p = pt[i - 1].Y - pt[i].Y, q = pt[i + 1].Y - pt[i].Y;
        double det = u * v * (u - v);
        if (p > 0 || q > 0 || det == 0) return pt[i].X;
        double a = (p * v - q * u) / det, b = (q * u * u - p * v * v) / det;
        if (!(a < 0)) return pt[i].X;
        var x = -b / (2 * a);
        return pt[i].X + Math.Clamp(x, Math.Min(u, v) / 2, Math.Max(u, v) / 2);
    }

    private static double[] Smooth(double[] y)
        => [.. y.Select((a, i) => i < 2 || i >= y.Length - 2 ? a : (-3 * y[i - 2] + 12 * y[i - 1] + 17 * a + 12 * y[i + 1] - 3 * y[i + 2]) / 35)];
}

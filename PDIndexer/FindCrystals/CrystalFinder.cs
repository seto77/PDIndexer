using Crystallography;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace PDIndexer;

/// <summary>261201Cl 追加 (試作): 「結晶をさがす」の検索の条件。観測した d (nm)、許容差と伸縮は比率</summary>
internal record FindRequest(double[] D, double Tolerance, double Stretch, byte[] Required, byte[] Excluded);

/// <summary>261201Cl 追加 (試作): 候補 1 件。似た登録は 1 行にまとめる (Members が登録の数)</summary>
internal class FindCandidate
{
    public int Index;
    public string Name;
    /// <summary>位置の合った本数 / 使った本数</summary>
    public int Matched, Used;
    /// <summary>ずれの二乗平均平方根 (比率) と、共通の倍率 (観測 d = 倍率 × 登録の d)</summary>
    public double Deviation, Scale = 1;
    public int Members = 1;
}

/// <summary>261201Cl 追加 (試作): 位置の照合による検索 (画面に依存しない)。登録の d は各結晶の強い線 最大 16 本</summary>
internal class CrystalFinder
{
    private record Entry(float[] D, byte[] Elements, string Name, string Key, (double A, double B, double C, double Alpha, double Beta, double Gamma) Cell);
    private readonly Entry[] entries;
    /// <summary>登録の中身 (直列化したもの)。作った時点の参照を持つので、後で一覧の行が消えたり替わったりしても、別の結晶を指さない</summary>
    private readonly byte[][] data;

    public CrystalFinder(byte[][] data, CancellationToken token)
    {
        this.data = data;
        entries = new Entry[data.Length];
        Parallel.For(0, data.Length, new ParallelOptions { CancellationToken = token }, i =>
        {
            var c = Get(i);
            if (c?.d == null || c.d.Length == 0) return;
            var el = (c.atoms ?? []).Select(a => a.AtomNo == 255 ? (byte)1 : a.AtomNo).Distinct().OrderBy(z => z).ToArray(); // 255 は重水素
            entries[i] = new Entry([.. c.d.OrderByDescending(d => d)], el, c.name ?? "", $"{c.name}|{c.sym}|{string.Join(",", el)}", c.CellOnlyValue);
        });
    }

    public Crystal2 Get(int index) => Crystal2.Deserialize(data[index]);

    /// <summary>順位は、合った本数の多い順・ずれの小さい順。Passed は元素の条件を通った登録の数</summary>
    public (List<FindCandidate> Candidates, int Passed) Find(FindRequest q, int max, IProgress<double> progress, CancellationToken token)
    {
        var obs = q.D.Where(d => double.IsFinite(d) && d > 0).OrderByDescending(d => d).ToArray();
        if (obs.Length == 0 || !(q.Tolerance > 0)) return ([], 0);
        int need = Math.Min(2, obs.Length), done = 0, passed = 0;
        var hits = new FindCandidate[entries.Length];
        Parallel.For(0, entries.Length, new ParallelOptions { CancellationToken = token }, i =>
        {
            if (Interlocked.Increment(ref done) % 1000 == 0) progress?.Report((double)done / entries.Length);
            var e = entries[i];
            if (e == null || e.Elements.Length == 0 && (q.Required.Length > 0 || q.Excluded.Length > 0)) return;
            foreach (var z in q.Required) if (Array.IndexOf(e.Elements, z) < 0) return;
            foreach (var z in e.Elements) if (Array.IndexOf(q.Excluded, z) >= 0) return;
            Interlocked.Increment(ref passed);

            var best = Match(obs, e.D, 1, q.Tolerance);
            double scale = 1;
            if (q.Stretch > 0)
            {// 伸縮: 観測と登録の組が許容差に入る倍率の区間の端を試す (区間の重なりはどれかの端を含むので、本数の最大を落とさない)。最後に、合った組の最小二乗で倍率を整える
                foreach (var o in obs)
                    foreach (var d in e.D)
                    {
                        double a = o / d, s1 = Math.Max(1 - q.Stretch, a / (1 + q.Tolerance)), s2 = Math.Min(1 + q.Stretch, a / (1 - q.Tolerance));
                        if (s1 > s2) continue;
                        var (m1, m2) = (Match(obs, e.D, s1, q.Tolerance), Match(obs, e.D, s2, q.Tolerance));
                        if (Better(m1, best)) (best, scale) = (m1, s1);
                        if (Better(m2, best)) (best, scale) = (m2, s2);
                    }
                if (best.K >= need)
                    for (int n = 0; n < 3; n++)
                    {
                        var s = Refine(obs, e.D, scale, q.Tolerance, q.Stretch);
                        var m = Match(obs, e.D, s, q.Tolerance);
                        if (!Better(m, best)) break;
                        (best, scale) = (m, s);
                    }
            }
            if (best.K >= need)
                hits[i] = new FindCandidate { Index = i, Name = e.Name, Matched = best.K, Used = obs.Length, Deviation = Math.Sqrt(best.Q / best.K), Scale = scale };
        });
        token.ThrowIfCancellationRequested();

        // 似た登録 (名前・空間群・元素が同じで、格子が 3 % 以内) は、順位の一番上の 1 行にまとめる
        var list = new List<FindCandidate>();
        var groups = new Dictionary<string, List<FindCandidate>>();
        foreach (var h in hits.Where(h => h != null).OrderByDescending(h => h.Matched).ThenBy(h => h.Deviation).ThenBy(h => Math.Abs(h.Scale - 1)))
        {
            var e = entries[h.Index];
            if (!groups.TryGetValue(e.Key, out var g)) groups[e.Key] = g = [];
            var same = g.Find(x => Near(entries[x.Index].Cell, e.Cell));
            if (same != null) { same.Members++; continue; }
            g.Add(h);
            if (list.Count < max) list.Add(h);
        }
        return (list, passed);
    }

    private static bool Near((double A, double B, double C, double Alpha, double Beta, double Gamma) a, (double A, double B, double C, double Alpha, double Beta, double Gamma) b)
        => Math.Abs(Math.Log(a.A / b.A)) < 0.03 && Math.Abs(Math.Log(a.B / b.B)) < 0.03 && Math.Abs(Math.Log(a.C / b.C)) < 0.03
        && Math.Abs(a.Alpha - b.Alpha) < 2 && Math.Abs(a.Beta - b.Beta) < 2 && Math.Abs(a.Gamma - b.Gamma) < 2;

    private static bool Better((int K, double Q) a, (int K, double Q) b) => a.K > b.K || a.K == b.K && a.Q < b.Q - 1e-12;

    /// <summary>今の倍率で一番近い組 (1 対 1 とは限らない) を使い、ずれの二乗和を最小にする倍率 Σa²/Σa を返す</summary>
    private static double Refine(double[] obs, float[] d, double s, double tol, double stretch)
    {
        double s1 = 0, s2 = 0;
        foreach (var o in obs)
        {
            double best = 0, dev = tol * (1 + 1e-9);
            foreach (var x in d)
                if (Math.Abs(o / (x * s) - 1) is var r && r <= dev) (best, dev) = (o / x, r);
            s1 += best;
            s2 += best * best;
        }
        return s1 == 0 ? s : Math.Clamp(s2 / s1, 1 - stretch, 1 + stretch);
    }

    /// <summary>観測 (d の大きい順) と予測を 1 対 1 に対応させ、本数 K を最大に、同数ならずれの二乗和 Q を最小にする (順序を保つ動的計画法)</summary>
    private static (int K, double Q) Match(double[] obs, float[] d, double s, double tol)
    {
        Span<double> f = stackalloc double[d.Length + 1]; // 値 = K − Q / big (big は Q の最大より大きいので、K が優先される)
        f.Clear();
        tol *= 1 + 1e-9; // 区間の端の丸め
        double big = tol * tol * obs.Length * 4;
        foreach (var o in obs)
        {
            double diag = 0, left = 0;
            for (int j = 1; j <= d.Length; j++)
            {
                var up = f[j];
                var v = Math.Max(up, left);
                var r = o / (d[j - 1] * s) - 1;
                if (Math.Abs(r) <= tol) v = Math.Max(v, diag + 1 - r * r / big);
                diag = up;
                f[j] = left = v;
            }
        }
        var k = (int)Math.Ceiling(f[d.Length] - 1e-12);
        return (k, (k - f[d.Length]) * big);
    }
}

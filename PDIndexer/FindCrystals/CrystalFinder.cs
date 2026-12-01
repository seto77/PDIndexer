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
    private record Entry(float[] D, byte[] Elements, string Name, string Key, (double A, double B, double C) Cell);
    private readonly Entry[] entries;
    private readonly Func<int, Crystal2> get;

    public CrystalFinder(int count, Func<int, Crystal2> get, Func<int, bool> use)
    {
        this.get = get;
        entries = new Entry[count];
        Parallel.For(0, count, i =>
        {
            if (!use(i)) return;
            var c = get(i);
            if (c?.d == null || c.d.Length == 0) return;
            var el = (c.atoms ?? []).Select(a => a.AtomNo == 255 ? (byte)1 : a.AtomNo).Distinct().OrderBy(z => z).ToArray(); // 255 は重水素
            var (A, B, C, _, _, _) = c.CellOnlyValue;
            entries[i] = new Entry([.. c.d.OrderByDescending(d => d)], el, c.name ?? "", $"{c.name}|{c.sym}|{string.Join(",", el)}", (A, B, C));
        });
    }

    public Crystal2 Get(int index) => get(index);

    /// <summary>順位は、合った本数の多い順・ずれの小さい順。Passed は元素の条件を通った登録の数</summary>
    public (List<FindCandidate> Candidates, int Passed) Find(FindRequest q, int max, IProgress<double> progress, CancellationToken token)
    {
        var obs = q.D.OrderByDescending(d => d).ToArray();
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
            if (q.Stretch > 0) // 伸縮: 観測と登録の組がちょうど重なる倍率だけを試す
                foreach (var o in obs)
                    foreach (var d in e.D)
                    {
                        var s = o / d;
                        if (Math.Abs(s - 1) > q.Stretch) continue;
                        var m = Match(obs, e.D, s, q.Tolerance);
                        if (m.K > best.K || m.K == best.K && m.Q < best.Q - 1e-12) (best, scale) = (m, s);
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

    private static bool Near((double A, double B, double C) a, (double A, double B, double C) b)
        => Math.Abs(a.A / b.A - 1) < 0.03 && Math.Abs(a.B / b.B - 1) < 0.03 && Math.Abs(a.C / b.C - 1) < 0.03;

    /// <summary>観測 (d の大きい順) と予測を 1 対 1 に対応させ、本数 K を最大に、同数ならずれの二乗和 Q を最小にする (順序を保つ動的計画法)</summary>
    private static (int K, double Q) Match(double[] obs, float[] d, double s, double tol)
    {
        Span<double> f = stackalloc double[d.Length + 1]; // 値 = K − Q / big (big は Q の最大より大きいので、K が優先される)
        f.Clear();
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

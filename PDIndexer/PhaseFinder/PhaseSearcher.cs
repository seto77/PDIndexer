using Crystallography;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace PDIndexer;

/// <summary>261201Cl 追加 (試作): 「結晶相検索」の検索の条件。観測した d (nm)、許容差と伸縮は比率。
/// Ranked は、登録の強い線ほど一致の重みを大きくするか (登録の順位は Cu Kα の X 線の強度なので、角度分散の X 線のときだけ)</summary>
internal record FindRequest(double[] D, double Tolerance, double Stretch, byte[] Required, byte[] Excluded, bool Ranked = true);

/// <summary>261201Cl 追加 (試作): 候補の 1 つの相。名前と空間群 (番号) が同じ登録をまとめたもの。Members は順位の順 (先頭が、この相を代表する登録)</summary>
internal class FindPhase
{
    public string Name;
    public List<FindCandidate> Members = [];
    /// <summary>ほかの候補に比べて見込みが小さいので、普段は表に出さない</summary>
    public bool Minor;
}

/// <summary>261201Cl 追加 (試作): 登録 1 件の照合の結果</summary>
internal class FindCandidate
{
    public int Index;
    public string Name;
    /// <summary>空間群 (SymmetryStatic.Symmetries の番号)</summary>
    public short Sym;
    /// <summary>位置の合った本数 / 使った本数</summary>
    public int Matched, Used;
    /// <summary>ずれの二乗平均平方根 (比率) と、共通の倍率 (観測 d = 倍率 × 登録の d)</summary>
    public double Deviation, Scale = 1;
    /// <summary>位置の合ったピークが、登録の強い線に当たる度合い (0〜1。ピークごとに 1 / (1 + 強さの順位 / 4) の平均)</summary>
    public double Weight;
    /// <summary>プロファイルとの照合で求めた整合度 (0〜1)。NaN は照合していない (「照合したら合わなかった」の 0 とは区別する)</summary>
    public double Agreement = double.NaN;
    /// <summary>順位の点数</summary>
    public double Score;
}

/// <summary>261201Cl 追加 (試作): 位置の照合による検索 (画面に依存しない)。登録の d は各結晶の強い線 最大 16 本</summary>
internal class PhaseSearcher
{
    /// <summary>D は d の大きい順、Rank はその線の強さの順位 (0 が最強)</summary>
    private record Entry(float[] D, byte[] Rank, byte[] Elements, string Name, short Sym, string Key);
    private readonly Entry[] entries;
    /// <summary>登録の中身 (直列化したもの)。作った時点の参照を持つので、後で一覧の行が消えたり替わったりしても、別の結晶を指さない</summary>
    private readonly byte[][] data;

    public PhaseSearcher(byte[][] data, CancellationToken token)
    {
        this.data = data;
        entries = new Entry[data.Length];
        Parallel.For(0, data.Length, new ParallelOptions { CancellationToken = token }, i =>
        {
            var c = Get(i);
            if (c?.d == null || c.d.Length == 0) return;
            var el = (c.atoms ?? []).Select(a => a.AtomNo == 255 ? (byte)1 : a.AtomNo).Distinct().OrderBy(z => z).ToArray(); // 255 は重水素
            var order = Enumerable.Range(0, c.d.Length).OrderByDescending(k => c.d[k]).ToArray(); // c.d は、計算強度の強い順
            entries[i] = new Entry([.. order.Select(k => c.d[k])], [.. order.Select(k => (byte)k)], el, c.name ?? "", c.sym, $"{NameKey(c.name ?? "")}|{SymmetryStatic.Symmetries[c.sym].SpaceGroupNumber}");
        });
    }

    /// <summary>同じ名前とみなすための形。空白の有無は区別しない (FeNaO2 と Fe Na O2)。鉱物名は大文字と小文字も区別しない (化学式では区別する: Co と CO)</summary>
    private static string NameKey(string name)
    {
        name = string.Concat(name.Where(c => !char.IsWhiteSpace(c)));
        return System.Text.RegularExpressions.Regex.IsMatch(name, "[a-z]{3}") ? name.ToLowerInvariant() : name;
    }

    public Crystal2 Get(int index) => Crystal2.Deserialize(data[index]);

    /// <summary>位置の照合。2 本以上 (検索に用いたピークが 1 本だけなら 1 本) 合った登録を、相にまとめて返す。Total は登録の数、Passed は元素の条件を通った登録の数</summary>
    public (List<FindPhase> Phases, int Passed, int Total) Find(FindRequest q, IProgress<double> progress, CancellationToken token)
    {
        var obs = q.D.Where(d => double.IsFinite(d) && d > 0).OrderByDescending(d => d).ToArray();
        if (obs.Length == 0 || !(q.Tolerance > 0)) return ([], 0, 0);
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
            if (best.K < need) return;
            double weight = 0;
            Span<bool> used = stackalloc bool[e.D.Length]; // 登録の 1 本は、1 回だけ使う
            foreach (var o in obs)
            {
                int line = -1;
                for (int j = 0; j < e.D.Length; j++)
                    if (!used[j] && Math.Abs(o / (e.D[j] * scale) - 1) <= q.Tolerance * (1 + 1e-9) && (line < 0 || e.Rank[j] < e.Rank[line])) line = j;
                if (line < 0) continue;
                used[line] = true;
                weight += 1 / (1 + e.Rank[line] / 4.0);
            }
            hits[i] = new FindCandidate { Index = i, Name = e.Name, Sym = e.Sym, Matched = best.K, Used = obs.Length, Deviation = Math.Sqrt(best.Q / best.K), Scale = scale, Weight = weight / obs.Length };
        });
        token.ThrowIfCancellationRequested();

        var found = hits.Where(h => h != null).ToList();
        return (Group(found, q, null), passed, found.Count);
    }

    /// <summary>点数を付けて、名前と空間群が同じ登録を 1 つの相にまとめる。相の順位は、その中で一番上の登録の順位
    /// 261201Cl 変更 (作者): 以前は、元素と格子の近さまで同じものだけをまとめていたので、組成や温度の違う登録が何行も並んだ</summary>
    private List<FindPhase> Group(IEnumerable<FindCandidate> candidates, FindRequest q, List<FindPhase> before)
    {
        var list = new List<FindPhase>();
        var phases = new Dictionary<string, FindPhase>();
        bool verified = before != null;
        // 点数 = 一致した割合 − ずれ + (照合したら、整合度。していなければ、登録の強い線に当たる度合い)。係数は、模擬の混合物で決めた (設計 §18)
        // 登録の強さの順位を使えないときは、本数の多い順・ずれの小さい順のまま
        foreach (var c in candidates)
            c.Score = !verified && !q.Ranked ? c.Matched - Math.Min(0.5, 0.4 * c.Deviation / q.Tolerance)
                : (double)c.Matched / c.Used - 0.25 * c.Deviation / q.Tolerance + (verified ? double.IsNaN(c.Agreement) ? 0 : 2 * c.Agreement : 0.5 * c.Weight);
        foreach (var c in candidates.OrderByDescending(c => c.Score).ThenByDescending(c => c.Matched).ThenBy(c => Math.Abs(c.Scale - 1)).ThenBy(c => c.Index))
        {
            var key = entries[c.Index].Key;
            if (!phases.TryGetValue(key, out var phase))
                list.Add(phases[key] = phase = new FindPhase { Name = c.Name });
            phase.Members.Add(c);
        }
        if (verified)
        {// 見込みの小さい相: 整合度が最良の 1/8 未満で、総合でも位置だけでも上位でないもの (微量な相を落とさないように、緩くしている)
            var top = before.Take(10).Select(p => entries[p.Members[0].Index].Key).ToHashSet();
            double best = candidates.Max(m => double.IsNaN(m.Agreement) ? 0 : m.Agreement);
            for (int i = 20; i < list.Count; i++)
                list[i].Minor = !list[i].Members.Any(m => m.Agreement >= best / 8) && !top.Contains(entries[list[i].Members[0].Index].Key);
        }
        else if (candidates.FirstOrDefault()?.Used > 3)
        {// 照合していなければ、一致が最多の半分未満 (ピークが 3 本以下のときは隠さない)
            int most = list.Max(p => p.Members.Max(m => m.Matched));
            foreach (var p in list) p.Minor = !p.Members.Any(m => m.Matched * 2 >= most);
        }
        return list;
    }

    private readonly ConcurrentDictionary<(double Wave, WaveSource Source, double MinD), ConcurrentDictionary<int, (double D, double I)[]>> lineCaches = [];
    private const int VerifyMax = 1000, MaxCaches = 4;

    /// <summary>線の位置と強度 (測定の範囲、その波長)。一度計算したものは使い回す。計算できなければ null</summary>
    public (double D, double I)[] Lines(int index, double wave, WaveSource source, double minD) => lineCaches.GetOrAdd((wave, source, minD), _ => []).GetOrAdd(index, k =>
    {
        try
        {
            var cry = Crystal2.GetCrystal(Get(k));
            cry.SetPlanes(1000, minD, true, true, false, true, HorizontalAxis.d, 1e-4, wave);
            cry.SetPeakIntensity(source, WaveColor.Monochrome, wave, null);
            return [.. cry.Plane.Where(p => p.Intensity > 0.002 && double.IsFinite(p.Intensity)).Select(p => (p.d, p.Intensity))];
        }
        catch { return null; }
    });

    /// <summary>位置の照合の上位を、プロファイルと照合して、並べ直す</summary>
    public List<FindPhase> Verify(List<FindPhase> phases, FindRequest q, ProfileVerifier verifier, WaveSource source, IProgress<double> progress, CancellationToken token)
    {
        var minD = verifier.MinD / (1 + q.Stretch);
        if (!lineCaches.ContainsKey((verifier.Wave, source, minD)) && lineCaches.Count >= MaxCaches) lineCaches.Clear();
        var all = phases.SelectMany(p => p.Members).OrderByDescending(c => c.Score).ToArray();
        int done = 0, n = Math.Min(all.Length, VerifyMax);
        var agreements = new double[n];
        Array.Fill(agreements, double.NaN);
        Parallel.For(0, n, new ParallelOptions { CancellationToken = token }, i =>
        {
            if (Lines(all[i].Index, verifier.Wave, source, minD) is { Length: > 0 } lines)
                agreements[i] = verifier.Agree(lines, all[i].Scale).Agreement;
            if (Interlocked.Increment(ref done) % 20 == 0) progress?.Report((double)done / n);
        });
        token.ThrowIfCancellationRequested();
        if (!agreements.Any(a => a > 0)) return phases; // どの候補も計算できない・差が付かないときは、位置の順位のまま
        for (int i = 0; i < n; i++) all[i].Agreement = agreements[i];
        return Group(all, q, phases);
    }

    private static bool Better((int K, double Q) a, (int K, double Q) b) => a.K > b.K || a.K == b.K && a.Q < b.Q - 1e-12;

    /// <summary>今の倍率で一番近い組 (1 対 1 とは限らない) を使い、ずれの二乗和を最小にする倍率 Σa²/Σa を返す</summary>
    private static double Refine(double[] obs, float[] d, double s, double tol, double stretch)
    {
        double s1 = 0, s2 = 0;
        Span<bool> used = stackalloc bool[d.Length]; // 登録の 1 本は、1 回だけ使う
        foreach (var o in obs)
        {
            int line = -1;
            double dev = tol * (1 + 1e-9);
            for (int j = 0; j < d.Length; j++)
                if (!used[j] && Math.Abs(o / (d[j] * s) - 1) is var r && r <= dev) (line, dev) = (j, r);
            if (line < 0) continue;
            used[line] = true;
            double a = o / d[line];
            s1 += a;
            s2 += a * a;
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

using Crystallography;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace PDIndexer;

/// <summary>261201Cl 追加 (試作): 「結晶相検索」の検索の条件。観測した d (nm)、許容差と伸縮は比率、Range は測定の範囲の d (nm)。
/// Ranked は、登録の強い線ほど一致の重みを大きくするか (登録の強さは X 線のものなので、角度分散の X 線のときだけ)。Cod は、COD の登録も検索するか</summary>
internal record FindRequest(double[] D, double Tolerance, double Stretch, byte[] Required, byte[] Excluded, bool Ranked = true, (double Min, double Max)? Range = null, bool Cod = false);

/// <summary>261201Cl 追加 (試作): 候補の 1 つの相。名前と空間群 (番号) が同じ登録をまとめたもの。Members は順位の順 (先頭が、この相を代表する登録)</summary>
internal class FindPhase
{
    public string Name;
    /// <summary>同じ相とみなすための鍵 (名前と空間群)</summary>
    public string Key;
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

/// <summary>261201Cl 追加 (試作): 結晶相検索 (画面に依存しない)。登録の線 (PowderLines) を、観測したピークの位置・実測のプロファイルと照合する</summary>
internal class PhaseSearcher
{
    /// <summary>登録 1 件。D・I は線の符号 (PowderLines)。線が無いとき (古い形式) は、Old に d (nm) の大きい順、Rank にその強さの順位 (0 が最強)</summary>
    private class Entry
    {
        public ushort[] D;
        public byte[] I;
        public float[] Old;
        public byte[] Rank, Elements;
        public string Name, Key;
        public short Sym;
    }
    private readonly Entry[] entries;
    /// <summary>登録の中身 (直列化したもの)。作った時点の参照を持つので、後で一覧の行が消えたり替わったりしても、別の結晶を指さない</summary>
    private readonly byte[][] data;
    private const int OldMax = 1000, MaxPhases = 10000, MaxOldLines = 20000;
    /// <summary>この番号から後は COD の登録</summary>
    public int CodStart { get; }
    public bool HasCod => CodStart < data.Length;

    /// <summary>lines は線の符号 (登録と同じ順)。null の所・足りない所は、登録の d (強い 16 本) で絞ってから、線をその場で計算する。codStart 番から後は COD の登録 (負なら無い)</summary>
    public PhaseSearcher(byte[][] data, (ushort[] D, byte[] I)[] lines, CancellationToken token, int codStart = -1)
    {
        this.data = data;
        CodStart = codStart < 0 ? data.Length : codStart;
        var keys = new ConcurrentDictionary<string, string>(); // 同じ鍵の文字列を、1 つだけ持つ
        entries = new Entry[data.Length];
        Parallel.For(0, data.Length, new ParallelOptions { CancellationToken = token }, i =>
        {
            var c = Get(i);
            var (d, strength) = lines != null && i < lines.Length ? lines[i] : (null, null);
            if (!PowderLines.Valid(d, strength)) (d, strength) = (null, null);
            if (c == null || d == null && (c.d == null || c.d.Length == 0)) return;
            var e = entries[i] = new Entry
            {
                D = d, I = strength, Name = c.name ?? "", Sym = c.sym,
                Elements = [.. (c.atoms ?? []).Select(a => a.AtomNo == 255 ? (byte)1 : a.AtomNo).Distinct().OrderBy(z => z)], // 255 は重水素
                Key = PhaseKey(c.name, c.sym),
            };
            e.Key = keys.GetOrAdd(e.Key, e.Key);
            if (d != null) return;
            var order = Enumerable.Range(0, c.d.Length).OrderByDescending(k => c.d[k]).ToArray(); // c.d は、計算強度の強い順
            (e.Old, e.Rank) = ([.. order.Select(k => c.d[k])], [.. order.Select(k => (byte)k)]);
        });
    }

    /// <summary>同じ名前とみなすための形。空白の有無は区別しない (FeNaO2 と Fe Na O2)。鉱物名は大文字と小文字も区別しない (化学式では区別する: Co と CO)</summary>
    private static string NameKey(string name)
    {
        name = string.Concat(name.Where(c => !char.IsWhiteSpace(c)));
        return System.Text.RegularExpressions.Regex.IsMatch(name, "[a-z]{3}") ? name.ToLowerInvariant() : name;
    }

    /// <summary>同じ相とみなすための鍵: 名前と空間群の番号</summary>
    public static string PhaseKey(string name, int sym) => $"{NameKey(name ?? "")}|{SymmetryStatic.Symmetries[sym].SpaceGroupNumber}";

    public Crystal2 Get(int index) => Crystal2.Deserialize(data[index]);

    /// <summary>登録の中身 (直列化したもの)。検索器を作り直しても、同じ登録は同じ参照なので、登録を見分けるのに使う</summary>
    public byte[] Data(int index) => data[index];

    private static bool Pass(Entry e, FindRequest q)
    {
        if (e == null || e.Elements.Length == 0 && (q.Required.Length > 0 || q.Excluded.Length > 0)) return false;
        foreach (var z in q.Required) if (Array.IndexOf(e.Elements, z) < 0) return false;
        foreach (var z in e.Elements) if (Array.IndexOf(q.Excluded, z) >= 0) return false;
        return true;
    }

    /// <summary>検索。verifier があれば (単色 X 線の 2θ)、すべての登録の線を実測のプロファイルと照合する。無ければ位置だけ。
    /// Total は候補の登録の数、Passed は元素の条件を通った登録の数、Verified は照合したか</summary>
    public (List<FindPhase> Phases, int Passed, int Total, bool Verified) Find(FindRequest q, ProfileVerifier verifier, IProgress<double> progress, CancellationToken token)
    {
        var obs = q.D.Where(d => double.IsFinite(d) && d > 0).OrderByDescending(d => d).ToArray();
        if (obs.Length == 0 || !(q.Tolerance > 0)) return ([], 0, 0, false);
        int done = 0, passed = 0, count = q.Cod ? entries.Length : CodStart;
        var hits = new FindCandidate[count];
        var byPosition = verifier == null;
        // 倍率 (符号の差) を、許容誤差の幅ごとに試す。0 が先 (同じ点数なら、伸縮の小さい方)、最後に両端
        double step = PowderLines.Step * Math.Log(1 + q.Tolerance);
        var limits = (Min: PowderLines.Step * Math.Log(1 - q.Stretch), Max: PowderLines.Step * Math.Log(1 + q.Stretch));
        double[] offsets = q.Stretch > 0 ? [0, .. Enumerable.Range(1, 10000).Select(k => k * step).TakeWhile(o => o < -limits.Min).SelectMany(o => new[] { o, -o }).Where(o => o > limits.Min && o < limits.Max), limits.Min, limits.Max] : [0];
        FindCandidate evaluate(int i, ushort[] d, byte[] intensity)
        {
            FindCandidate best = null;
            foreach (var offset in offsets)
            {
                var r = verifier.Evaluate(d, intensity, offset, q.Stretch > 0 ? limits : null);
                if (!(r.Agreement > 0) && r.Matched * 2 < obs.Length) continue; // 整合度が 0 でも、半分以上の位置が合えば残す
                if (r.Matched == 0 && !(r.Agreement > 0)) continue;
                var score = (double)r.Matched / obs.Length + 2 * r.Agreement - 0.25 * r.Deviation;
                if (best != null && score <= best.Score) continue;
                best = new FindCandidate { Index = i, Name = entries[i].Name, Sym = entries[i].Sym, Matched = r.Matched, Used = obs.Length, Deviation = r.Deviation * q.Tolerance, Scale = q.Stretch > 0 ? Math.Exp((offset + r.Ratio) / PowderLines.Step) : 1, Agreement = r.Agreement, Score = score };
            }
            return best;
        }
        Parallel.For(0, count, new ParallelOptions { CancellationToken = token }, i =>
        {
            if (Interlocked.Increment(ref done) % 1000 == 0) progress?.Report((double)done / count);
            var e = entries[i];
            if (!Pass(e, q)) return;
            Interlocked.Increment(ref passed);
            hits[i] = !byPosition && e.D != null ? evaluate(i, e.D, e.I) : FindByPosition(i, e, obs, q);
        });
        token.ThrowIfCancellationRequested();
        if (!byPosition)
        {// 線を持っていない登録: 位置の上位だけ、線を計算して照合する
            var old = Enumerable.Range(0, hits.Length).Where(i => hits[i] != null && entries[i].D == null).OrderByDescending(i => PositionScore(hits[i], q)).ToArray();
            foreach (var i in old.Skip(OldMax)) hits[i] = null;
            if (oldLines.Count > MaxOldLines) oldLines.Clear();
            Parallel.ForEach(old.Take(OldMax), new ParallelOptions { CancellationToken = token }, i =>
            {
                var (d, s) = OldLines(i);
                if (d != null) hits[i] = evaluate(i, d, s);
                else hits[i].Score = (double)hits[i].Matched / obs.Length - 0.25 * hits[i].Deviation / q.Tolerance; // 線を計算できない登録は、位置の分だけの点数
            });
            token.ThrowIfCancellationRequested();
            if (!hits.Any(h => h is { Agreement: > 0 }))
            {// どれも合わないときは、位置だけで並べる。線のある登録の整合度は 0 (照合していないのではない)
                var position = Find(q, null, progress, token);
                foreach (var c in position.Phases.SelectMany(p => p.Members))
                    if (entries[c.Index].D != null) c.Agreement = 0;
                return (position.Phases, position.Passed, position.Total, position.Phases.Any(p => p.Members.Any(m => m.Agreement == 0)));
            }
        }
        var found = hits.Where(h => h != null).ToList();
        foreach (var c in found) if (byPosition) c.Score = PositionScore(c, q);
        return (Group(found, q, !byPosition), passed, found.Count, !byPosition);
    }

    private readonly ConcurrentDictionary<int, (ushort[] D, byte[] I)> oldLines = [];
    private (ushort[] D, byte[] I) OldLines(int index) => oldLines.GetOrAdd(index, i => PowderLines.Make(Get(i)));

    /// <summary>位置だけの点数: 一致した割合 − ずれ + 登録の強い線に当たる度合い。登録の強さの順位を使えないときは、本数の多い順・ずれの小さい順</summary>
    private static double PositionScore(FindCandidate c, FindRequest q)
        => q.Ranked ? (double)c.Matched / c.Used - 0.25 * c.Deviation / q.Tolerance + 0.5 * c.Weight : c.Matched - Math.Min(0.5, 0.4 * c.Deviation / q.Tolerance);

    /// <summary>位置の照合。使う線は、登録の、測定の範囲で強い 16 本 (線を持たない登録では、登録の d)。2 本以上 (検索に用いたピークが 1 本だけなら 1 本) 合えば返す</summary>
    private FindCandidate FindByPosition(int index, Entry e, double[] obs, FindRequest q)
    {
        int need = Math.Min(2, obs.Length);
        var (lines, ranks) = e.D != null ? Strong(e.D, e.I, q.Range, q.Stretch) : (e.Old, e.Rank);
        if (lines.Length == 0) return null;
        var best = Match(obs, lines, 1, q.Tolerance);
        double scale = 1;
        if (q.Stretch > 0)
        {// 伸縮: 観測と登録の組が許容差に入る倍率の区間の端を試す (区間の重なりはどれかの端を含むので、本数の最大を落とさない)。最後に、合った組の最小二乗で倍率を整える
            foreach (var o in obs)
                foreach (var d in lines)
                {
                    double a = o / d, s1 = Math.Max(1 - q.Stretch, a / (1 + q.Tolerance)), s2 = Math.Min(1 + q.Stretch, a / (1 - q.Tolerance));
                    if (s1 > s2) continue;
                    var (m1, m2) = (Match(obs, lines, s1, q.Tolerance), Match(obs, lines, s2, q.Tolerance));
                    if (Better(m1, best)) (best, scale) = (m1, s1);
                    if (Better(m2, best)) (best, scale) = (m2, s2);
                }
            if (best.K >= need)
                for (int n = 0; n < 3; n++)
                {
                    var s = Refine(obs, lines, scale, q.Tolerance, q.Stretch);
                    var m = Match(obs, lines, s, q.Tolerance);
                    if (!Better(m, best)) break;
                    (best, scale) = (m, s);
                }
        }
        if (best.K < need) return null;
        double weight = 0;
        Span<bool> used = stackalloc bool[lines.Length]; // 登録の 1 本は、1 回だけ使う
        foreach (var o in obs)
        {
            int line = -1;
            for (int j = 0; j < lines.Length; j++)
                if (!used[j] && Math.Abs(o / (lines[j] * scale) - 1) <= q.Tolerance * (1 + 1e-9) && (line < 0 || ranks[j] < ranks[line])) line = j;
            if (line < 0) continue;
            used[line] = true;
            weight += 1 / (1 + ranks[line] / 4.0);
        }
        return new FindCandidate { Index = index, Name = e.Name, Sym = e.Sym, Matched = best.K, Used = obs.Length, Deviation = Math.Sqrt(best.Q / best.K), Scale = scale, Weight = weight / obs.Length };
    }

    /// <summary>測定の範囲で強い 16 本の d (nm、大きい順) と、強さの順位</summary>
    private static (float[] D, byte[] Rank) Strong(ushort[] d, byte[] intensity, (double Min, double Max)? range, double stretch)
    {
        var (min, max) = range ?? (0, double.PositiveInfinity);
        var strong = Enumerable.Range(0, d.Length).Select(j => (D: PowderLines.Spacing(d[j]), I: intensity[j])).Where(z => z.D * (1 + stretch) >= min && z.D * (1 - stretch) <= max)
            .OrderBy(z => z.I).Take(16).Select((z, k) => (z.D, Rank: (byte)k)).OrderByDescending(z => z.D).ToArray(); // 符号の小さい方が強い
        return ([.. strong.Select(z => (float)z.D)], [.. strong.Select(z => z.Rank)]);
    }

    /// <summary>高さを比べられないとき (EDX など) に、既知の相で説明できるピーク: 測定の範囲で強い 16 本のどれかと、位置が合うもの</summary>
    public static double[] ExplainedByPosition(double[] d, IEnumerable<(ushort[] D, byte[] I)> known, FindRequest q)
    {
        var lines = known.Where(k => k.D != null).SelectMany(k => Strong(k.D, k.I, q.Range, 0).D).ToArray();
        Array.Sort(lines, (a, b) => b.CompareTo(a));
        var obs = d.Distinct().OrderByDescending(v => v).ToArray();
        // 候補の検索と同じく、本数を最大に、同数ならずれを最小にする対応 (既知の相の順序に依らない)
        var f = new double[obs.Length + 1, lines.Length + 1];
        double big = q.Tolerance * q.Tolerance * (obs.Length + 1) * 4;
        double gain(int i, int j) => Math.Abs(obs[i - 1] / lines[j - 1] - 1) is var r && r <= q.Tolerance ? f[i - 1, j - 1] + 1 - r * r / big : double.NegativeInfinity;
        for (int i = 1; i <= obs.Length; i++)
            for (int j = 1; j <= lines.Length; j++)
                f[i, j] = Math.Max(Math.Max(f[i - 1, j], f[i, j - 1]), gain(i, j));
        var explained = new HashSet<double>();
        for (int i = obs.Length, j = lines.Length; i > 0 && j > 0;)
            if (f[i, j] == f[i - 1, j]) i--;
            else if (f[i, j] == f[i, j - 1]) j--;
            else
            {
                explained.Add(obs[i - 1]);
                i--;
                j--;
            }
        return [.. d.Where(explained.Contains)];
    }

    /// <summary>名前と空間群が同じ登録を 1 つの相にまとめる。相の順位は、その中で一番上の登録の順位
    /// 261201Cl 変更 (作者): 以前は、元素と格子の近さまで同じものだけをまとめていたので、組成や温度の違う登録が何行も並んだ</summary>
    private List<FindPhase> Group(List<FindCandidate> candidates, FindRequest q, bool verified)
    {
        static int compare(FindCandidate a, FindCandidate b)
        {
            int c = b.Score.CompareTo(a.Score);
            if (c == 0) c = b.Matched.CompareTo(a.Matched);
            if (c == 0) c = Math.Abs(a.Scale - 1).CompareTo(Math.Abs(b.Scale - 1));
            return c == 0 ? a.Index.CompareTo(b.Index) : c;
        }
        var phases = new Dictionary<string, FindPhase>();
        foreach (var c in candidates)
        {
            var key = entries[c.Index].Key;
            if (!phases.TryGetValue(key, out var phase)) phases[key] = phase = new FindPhase { Key = key };
            phase.Members.Add(c);
        }
        Parallel.ForEach(phases.Values, p =>
        {
            p.Members.Sort(compare);
            p.Name = p.Members[0].Name;
        });
        var list = phases.Values.ToList();
        list.Sort((a, b) => compare(a.Members[0], b.Members[0]));
        if (list.Count == 0) return list;
        var keep = new HashSet<string>(); // 位置の上位 10 相
        if (verified)
        {// 見込みの小さい相: 整合度が最良の 1/8 未満で、総合 20 位・位置 10 位にも入らないもの (微量な相を落とさないように、緩くしている)
            foreach (var c in candidates.OrderByDescending(c => (double)c.Matched / c.Used - 0.25 * c.Deviation / q.Tolerance))
                if (keep.Add(entries[c.Index].Key) && keep.Count == 10) break;
            double best = candidates.Where(m => m.Agreement > 0).Select(m => m.Agreement).DefaultIfEmpty(0).Max();
            for (int i = 20; i < list.Count; i++)
                list[i].Minor = !list[i].Members.Any(m => m.Agreement >= best / 8) && !keep.Contains(list[i].Key);
        }
        else if (list[0].Members[0].Used > 3)
        {// 照合していなければ、一致が最多の半分未満 (ピークが 3 本以下のときは隠さない)
            int most = list.Max(p => p.Members.Max(m => m.Matched));
            foreach (var p in list) p.Minor = !p.Members.Any(m => m.Matched * 2 >= most);
        }
        return list.Count <= MaxPhases ? list : [.. list.Where((p, i) => i < MaxPhases || keep.Contains(p.Key))];
    }

    private readonly ConcurrentDictionary<(double Wave, WaveSource Source, double MinD), ConcurrentDictionary<int, (double D, double I)[]>> lineCaches = [];
    private const int MaxCaches = 4;

    /// <summary>線の位置と強度 (構造から計算。測定の範囲、その波長)。一度計算したものは使い回す。計算できなければ null。候補を描くときと、採用した相を差し引くときに使う</summary>
    public (double D, double I)[] Lines(int index, double wave, WaveSource source, double minD)
    {
        if (!lineCaches.ContainsKey((wave, source, minD)) && lineCaches.Count >= MaxCaches) lineCaches.Clear();
        return lineCaches.GetOrAdd((wave, source, minD), _ => []).GetOrAdd(index, k => Lines(Get(k), wave, source, minD));
    }

    public static (double D, double I)[] Lines(Crystal2 c, double wave, WaveSource source, double minD) => Lines(Crystal2.GetCrystal(c), wave, source, minD);

    /// <summary>cry の面の一覧は、計算したものに替わる</summary>
    public static (double D, double I)[] Lines(Crystal cry, double wave, WaveSource source, double minD)
    {
        try
        {
            cry.SetPlanes(1000, minD, true, true, false, true, HorizontalAxis.d, 1e-4, wave);
            cry.SetPeakIntensity(source, WaveColor.Monochrome, wave, null);
            return [.. cry.Plane.Where(p => p.Intensity > 0.002 && double.IsFinite(p.Intensity)).Select(p => (p.d, p.Intensity))];
        }
        catch { return null; }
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

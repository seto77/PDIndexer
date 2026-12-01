using Crystallography;
using System;
using System.Collections.Generic;
using System.Linq;

namespace PDIndexer;

/// <summary>261201Cl 追加 (試作): 候補の回折線のうち、実測のプロファイルにあるもの・無いもの・混み合っていて分からないもの</summary>
internal enum LineState { Undecided, Present, Absent }

/// <summary>261201Cl 追加 (試作): 候補の回折線 (位置と強度) を、実測のプロファイルと照合する (画面に依存しない。横軸は 2θ [度]、強度はリニア)。
/// 良い証拠は、検索に用いたピークからだけ取る。ほかの場所は、「あるはずの線が無い」ことの減点にだけ使う (ほかの相の線は足されるだけなので、実測が計算より大きいことは、減点の理由にならない)。</summary>
internal class ProfileVerifier
{
    private const double Penalty = 2, Margin = 0.7; // 計算が実測を超えた分の重みと、強度の乱れ (選択配向など) の余裕
    private const int MaxLines = 60;
    private readonly double[] x, net, noise;
    private double[] peaks, heights;
    private readonly double tolerance, gap;
    private readonly (double Min, double Max)[] masks;
    /// <summary>半値幅 (2θ、度)</summary>
    public double Fwhm { get; }
    /// <summary>波長 (nm)、測定の範囲で見える最小の d (nm)</summary>
    public double Wave { get; }
    public double MinD { get; }

    /// <summary>照合に使えるか (検索に用いたピークが、雑音と丸めの誤差を超える山として見えていて、その幅が測れるか)</summary>
    public bool Usable { get; }

    /// <summary>profile は横軸 2θ (度) の昇順 (同じ値は無い)、peaksD は検索に用いたピークの d (nm)、tolerance は d の許容誤差 (比率)、masks はマスクした区間 (2θ)</summary>
    public ProfileVerifier(PointD[] profile, double wave, double[] peaksD, double tolerance, (double Min, double Max)[] masks = null)
    {
        (Wave, this.tolerance, this.masks) = (wave, tolerance, masks ?? []);
        (x, net, noise, peaks, heights) = ([], [], [], [], []);
        if (profile.Length < 11) return;
        x = [.. profile.Select(p => p.X)];
        (net, noise) = PeakDetector.Net([.. profile.Select(p => p.Y)]);
        MinD = Math.Max(wave / 2 / Math.Sin(x[^1] * Math.PI / 360) * 0.99 / (1 + tolerance), 0.05); // 0.05 nm より小さい d の線は多すぎるので計算しない (無い線としても扱わない)
        var steps = Enumerable.Range(1, x.Length - 1).Select(i => x[i] - x[i - 1]).OrderBy(v => v).ToArray();
        var step = steps[steps.Length / 2];
        gap = 4 * step;
        peaks = [.. peaksD.Where(d => d >= MinD).Select(ToAngle).Where(Covered).OrderBy(a => a)];
        // 幅: 検索に用いたピークのうち、両側で半分の高さを横切るもの。強い 5 本の中央値
        var rounding = 1e-9 * profile.Max(p => Math.Abs(p.Y));
        var widths = peaks.Where(a => Height(a, 0) is var h && h > 5 * noise[At(a)] && h > rounding).Select(a => (H: Height(a, 0), W: Width(a))).Where(q => double.IsFinite(q.W)).OrderByDescending(q => q.H).Take(5).Select(q => q.W).OrderBy(q => q).ToArray();
        if (widths.Length == 0) return;
        Fwhm = Math.Max(widths[widths.Length / 2], 2 * step);
        gap = Math.Max(gap, Fwhm);
        heights = [.. peaks.Select(a => Height(a, Fwhm / 2))];
        Usable = heights.Sum() > 0;
        if (Usable) MakeTables();
    }

    #region 既知の相を除く
    private const double Remain = 0.35; // 残りの高さが、元の高さのこの割合に満たなければ、既知の相で説明できるとみなす
    /// <summary>検索に用いるピークの高さから既知の相の分を引き、ほとんど残らないピークの d (nm) を返す。
    /// 既知の相の尺度は、主な線 (計算の高さが最大の 10 % より大きい線) の「実測 / 計算」の中央値。プロファイルに無い相では、多くの線で実測が 0 に近いので、小さくなる。
    /// 減点に使う実測の高さは変えない (引き過ぎたときに、あるはずの線が無いと誤らないように)。
    /// basis は、プロファイルから検出した主なピークの d (nm)。既知の相の線の位置は、検索に用いるピークでなく、これに合わせる (ほかの相のピークだけを選んだときに、その相のピークに合わせてしまわないように)</summary>
    public double[] Subtract(IEnumerable<(double D, double I)[]> known, double[] basis)
    {
        if (!Usable) return [];
        double[] at = [.. basis.Where(d => d >= MinD).Select(ToAngle)];
        var explained = new double[peaks.Length];
        foreach (var lines in known)
        {
            if (lines is not { Length: > 0 }) continue;
            var m = MakeModel(lines, 1, at);
            var top = m.C.DefaultIfEmpty(0).Max();
            var ratios = Enumerable.Range(0, m.X.Length).Where(j => m.C[j] > 0.1 * top && double.IsFinite(m.H[j])).Select(j => m.H[j] / m.C[j]).OrderBy(r => r).ToArray();
            if (ratios.Length == 0) continue;
            for (int p = 0; p < peaks.Length; p++) explained[p] += ratios[(ratios.Length - 1) / 2] * m.P[p];
        }
        var gone = Enumerable.Range(0, peaks.Length).Where(p => heights[p] - explained[p] < Remain * heights[p]).Select(p => ToSpacing(peaks[p])).ToArray();
        for (int p = 0; p < peaks.Length; p++) heights[p] = Math.Max(0, heights[p] - explained[p]);
        return gone;
    }

    /// <summary>検索に用いるピークを、d (nm) にあるもののうち、残りの高さの大きい max 本にする。戻り値は、その d (大きい順)</summary>
    public double[] Keep(double[] d, int max)
    {
        var keep = Enumerable.Range(0, peaks.Length).Where(p => d.Any(q => Math.Abs(ToSpacing(peaks[p]) / q - 1) < 1e-9)).OrderByDescending(p => heights[p]).Take(max).Order().ToArray();
        (peaks, heights) = ([.. keep.Select(p => peaks[p])], [.. keep.Select(p => heights[p])]);
        if (Usable) SetPickCodes();
        return [.. peaks.Select(ToSpacing)];
    }

    private double ToSpacing(double a) => Wave / 2 / Math.Sin(a * Math.PI / 360);
    #endregion

    #region 登録の線 (PowderLines の符号) との、速い照合
    private const double MinIntensity = 0.002; // 測定の範囲の最強に対して、これより弱い線は使わない
    private const int StrongLines = 16; // 本数を数えるのに使う線 (測定の範囲で強い順)。全部の線で数えると、線の多い相が、弱い線を寄せ集めて上に来る
    /// <summary>符号 → 2θ (測定の範囲の外は 0)・その窓の中の実測の高さ (測っていない所は +∞)・雑音・強度に掛ける係数 (LP / d²)</summary>
    private float[] tableX, tableH, tableN, tableF;
    private double[] pickCode, pickHalf;

    /// <summary>1 つの登録の照合の結果。Matched は測定の範囲で強い 16 本に当たるピークの数、Deviation は許容誤差に対する比、Ratio は共通の倍率 (符号の差)</summary>
    public readonly record struct Evaluation(double Agreement, double Scale, double Ratio, int Matched, double Deviation);

    private void MakeTables()
    {
        tableX = new float[65536];
        tableH = new float[65536];
        tableN = new float[65536];
        tableF = new float[65536];
        for (int i = Math.Max(0, (int)PowderLines.Code(MinD)); i < 65536; i++)
        {
            var d = PowderLines.Spacing(i);
            var a = ToAngle(d);
            if (a >= 999 || a > ToAngle(d * (1 + tolerance)) && ToAngle(d * (1 + tolerance)) > x[^1]) continue; // 測定の端より許容誤差の分だけ外までは、係数だけを入れる (共通の倍率を推定するため)
            if (ToAngle(d / (1 + tolerance)) < x[0]) break;
            double sin = Wave / 2 / d, theta = Math.Asin(sin), cos2 = Math.Cos(2 * theta);
            tableF[i] = (float)((1 + cos2 * cos2) / Math.Sin(2 * theta) / sin / (d * d));
            if (a < x[0] || a > x[^1]) continue;
            tableX[i] = (float)a;
            tableH[i] = Covered(a) ? (float)Height(a, Half(a)) : float.PositiveInfinity;
            tableN[i] = (float)noise[At(a)];
        }
        SetPickCodes();
    }

    private void SetPickCodes()
    {
        pickCode = [.. peaks.Select(a => PowderLines.Code(ToSpacing(a)))];
        pickHalf = [.. peaks.Select(a => Math.Abs(PowderLines.Code(ToSpacing(a + Half(a))) - PowderLines.Code(ToSpacing(a))))];
    }

    /// <summary>offset は、登録の線に掛ける倍率 (符号の差)。limits は、伸縮を許すときの、倍率 (微調整を含む) の範囲 (符号の差。ずれも、共通の倍率を掛けた後で測る)</summary>
    public Evaluation Evaluate(ushort[] lineD, byte[] lineI, double offset, (double Min, double Max)? limits = null)
    {
        Span<double> code = stackalloc double[lineD.Length];
        Span<float> v = stackalloc float[lineD.Length];
        int m = Take(lineD, lineI, offset, offset, true, code, v);
        if (m == 0) return default;

        // 共通の倍率: それぞれのピークの許容誤差の中で一番強い線との差の、中央値
        double tol = PowderLines.Step * Math.Log(1 + tolerance);
        Span<double> ratios = stackalloc double[pickCode.Length];
        int r = 0;
        for (int p = 0; p < pickCode.Length; p++)
        {
            float best = 0;
            for (int j = 0; j < m; j++)
                if (Math.Abs(pickCode[p] - code[j]) <= tol && v[j] > best) (best, ratios[r]) = (v[j], pickCode[p] - code[j]);
            if (best > 0) r++;
        }
        if (r == 0) return default;
        ratios[..r].Sort();
        var ratio = ratios[r / 2];
        if (limits is { } l) ratio = Math.Clamp(ratio, l.Min - offset, l.Max - offset);
        m = Take(lineD, lineI, offset, offset + ratio, false, code, v); // 測定の範囲に入る線を、微調整の後の位置で選び直す
        if (m == 0) return default;

        // 線の位置・計算の高さ (近い線を足す)・実測の高さ
        Span<float> lx = stackalloc float[m], h = stackalloc float[m], s3 = stackalloc float[m], calc = stackalloc float[m];
        for (int j = 0; j < m; j++)
        {
            var i = (int)(code[j] + ratio + 0.5);
            if ((uint)i >= 65536 || tableX[i] <= 0) (lx[j], h[j], s3[j]) = (float.NaN, float.PositiveInfinity, 0);
            else (lx[j], h[j], s3[j]) = (tableX[i], tableH[i], 3 * tableN[i]);
        }
        for (int j = 0; j < m; j++)
        {
            double sum = v[j];
            for (int k = j - 1; k >= 0 && Math.Abs(lx[k] - lx[j]) < 3 * Fwhm; k--) sum += v[k] * Shape(lx[k] - lx[j]);
            for (int k = j + 1; k < m && Math.Abs(lx[k] - lx[j]) < 3 * Fwhm; k++) sum += v[k] * Shape(lx[k] - lx[j]);
            calc[j] = (float)sum;
        }
        Span<double> at = stackalloc double[pickCode.Length]; // ピークの位置での計算の高さ
        double total = 0;
        for (int p = 0; p < pickCode.Length; p++)
        {
            at[p] = 0;
            for (int j = 0; j < m; j++)
                if (Math.Abs(code[j] + ratio - pickCode[p]) <= pickHalf[p] && calc[j] > at[p]) at[p] = calc[j];
            total += heights[p];
        }

        // 尺度を折れ点で試す (Best と同じ)
        double bestE = 0, bestS = 0;
        for (int t = 0; t < pickCode.Length + m; t++)
        {
            double s = t < pickCode.Length ? at[t] > 0 ? heights[t] / at[t] : 0 : float.IsFinite(h[t - pickCode.Length]) ? (h[t - pickCode.Length] + s3[t - pickCode.Length]) / (Margin * v[t - pickCode.Length]) : 0;
            if (!(s > 0)) continue;
            double e = 0;
            for (int p = 0; p < pickCode.Length; p++) e += Math.Min(heights[p], s * at[p]);
            for (int j = 0; j < m && e > bestE; j++)
            {
                var over = Margin * s * v[j] - h[j] - s3[j];
                if (over > 0) e -= Penalty * over;
            }
            if (e > bestE) (bestE, bestS) = (e, s);
        }

        // 測定の範囲で (マスクした所などを除いて) 強い 16 本に、1 対 1 で当たるピークの数。16 位と同じ強さの線は、d の大きい順に採る
        Span<float> sorted = stackalloc float[m];
        int covered = 0;
        for (int j = 0; j < m; j++)
            if (float.IsFinite(h[j])) sorted[covered++] = v[j];
        sorted[..covered].Sort();
        var limit = covered > StrongLines ? sorted[covered - StrongLines] : 0;
        int ties = StrongLines;
        for (int j = 0; j < m; j++)
            if (float.IsFinite(h[j]) && v[j] > limit) ties--;
        int strong = 0;
        for (int j = 0; j < m; j++)
            if (float.IsFinite(h[j]) && (v[j] > limit || v[j] == limit && ties-- > 0)) code[strong++] = code[j];
        m = strong;
        var (matched, q) = Match(code[..m], limits != null ? ratio : 0, tol);
        return new Evaluation(total > 0 ? bestE / total : 0, bestS, ratio, matched, matched == 0 ? 1 : Math.Sqrt(q / matched));
    }

    /// <summary>shift だけずらしたときに測定の範囲に入る線 (wide なら、端を許容誤差の分だけ広げる) の、符号 (offset だけずらしたもの) と、
    /// 観測できる (マスクなどされていない) 最強の線に対する強度。弱い線は除く。戻り値は本数</summary>
    private int Take(ushort[] lineD, byte[] lineI, double offset, double shift, bool wide, Span<double> code, Span<float> v)
    {
        int n = 0, m = 0;
        float max = 0;
        for (int j = 0; j < lineD.Length; j++)
        {
            var i = (int)(lineD[j] + shift + 0.5);
            if ((uint)i >= 65536 || (wide ? tableF[i] : tableX[i]) <= 0) continue;
            var w = PowderLines.Strength[lineI[j]] * tableF[i];
            (code[n], v[n]) = (lineD[j] + offset, w);
            n++;
            if (w > max && float.IsFinite(tableH[i])) max = w;
        }
        if (max == 0) return 0;
        for (int j = 0; j < n; j++)
            if (v[j] >= MinIntensity * max) (code[m], v[m++]) = (code[j], v[j] / max);
        return m;
    }

    /// <summary>ピーク (pickCode) と線を、許容誤差の中で 1 対 1 に対応させ、本数を最大に、同数ならずれの二乗和 (許容誤差に対する比) を最小にする。どちらも d の大きい順</summary>
    private (int K, double Q) Match(ReadOnlySpan<double> code, double offset, double tol)
    {
        Span<double> f = stackalloc double[code.Length + 1]; // 値 = K − Q / big (big は Q の最大より大きいので、K が優先される)
        f.Clear();
        double big = pickCode.Length * 4, limit = tol * (1 + 1e-9);
        for (int p = 0; p < pickCode.Length; p++)
        {
            double diag = 0, left = 0;
            for (int j = 1; j <= code.Length; j++)
            {
                var up = f[j];
                var value = Math.Max(up, left);
                var r = pickCode[p] - code[j - 1] - offset;
                if (Math.Abs(r) <= limit) value = Math.Max(value, diag + 1 - r * r / (tol * tol) / big);
                diag = up;
                f[j] = left = value;
            }
        }
        var k = (int)Math.Ceiling(f[code.Length] - 1e-12);
        return (k, (k - f[code.Length]) * big);
    }
    #endregion

    /// <summary>a の所を測っているか (測定の範囲の外・点の抜けた所・マスクした所では、線の有無を言えない)</summary>
    private bool Covered(double a)
    {
        if (!(a >= x[0] && a <= x[^1])) return false;
        int i = Array.BinarySearch(x, a);
        if (i < 0 && x[~i] - x[~i - 1] > gap) return false;
        foreach (var (min, max) in masks)
            if (a + Fwhm / 2 > min && a - Fwhm / 2 < max) return false;
        return true;
    }

    private double ToAngle(double d) => Wave / 2 / d is var s && s >= 1 ? 999 : 2 * Math.Asin(s) * 180 / Math.PI;

    /// <summary>a に一番近い点の番号</summary>
    private int At(double a)
    {
        int i = Array.BinarySearch(x, a);
        if (i < 0) i = ~i;
        if (i >= x.Length) return x.Length - 1;
        return i > 0 && a - x[i - 1] < x[i] - a ? i - 1 : i;
    }

    /// <summary>a ± half の中の、背景を除いた高さの最大 (負は 0)。中に点が無ければ、一番近い点</summary>
    private double Height(double a, double half)
    {
        int i = Array.BinarySearch(x, a - half);
        if (i < 0) i = ~i;
        if (i >= x.Length || x[i] > a + half) return Math.Max(0, net[At(a)]);
        double best = 0;
        for (; i < x.Length && x[i] <= a + half; i++) best = Math.Max(best, net[i]);
        return best;
    }

    private double Width(double a)
    {
        int i = At(a), p = i, q = i;
        var h = net[i] / 2;
        while (p >= 0 && net[p] > h) p--;
        while (q < net.Length && net[q] > h) q++;
        return p < 0 || q >= net.Length ? double.NaN : x[q] - x[p];
    }

    private double Shape(double u)
    {
        u = u / Fwhm * 2;
        return Math.Abs(u) > 6 ? 0 : 0.5 * Math.Exp(-Math.Log(2) * u * u) + 0.5 / (1 + u * u);
    }

    /// <summary>線の位置の窓の半分の幅: 半値幅の半分か、d の 0.15 % の広い方</summary>
    private double Half(double a) => Math.Max(Fwhm / 2, 0.0015 * 2 * Math.Tan(a * Math.PI / 360) * 180 / Math.PI);

    /// <summary>Index: 元の線の番号、X・I: 2θ と相対強度、H: 窓の中の実測の高さ、C: その位置での計算の高さ、P: 検索に用いたピークの位置での計算の高さ</summary>
    private record Model(int[] Index, double[] X, double[] I, double[] H, double[] C, double[] P);

    /// <summary>lines (d [nm] と相対強度) を、共通の倍率 (許容誤差の内。検索に用いたピーク、または basis [2θ] との比の中央値) を掛けて、2θ に並べる</summary>
    private Model MakeModel((double D, double I)[] lines, double scale, double[] basis = null)
    {// scale が 1 でないとき (伸縮したとき) は、採点のときに決めた倍率なので、そのまま使う
        var ratios = new List<double>();
        foreach (var a in basis ?? peaks)
        {
            double o = Wave / 2 / Math.Sin(a * Math.PI / 360), best = 0, r = 0;
            foreach (var (d, i) in lines)
                if (Math.Abs(o / (d * scale) - 1) <= tolerance && i > best) (best, r) = (i, o / d);
            if (best > 0) ratios.Add(r);
        }
        ratios.Sort();
        var s = ratios.Count == 0 || scale != 1 ? scale : ratios[ratios.Count / 2];
        var l = lines.Select((q, k) => (X: ToAngle(q.D * s), q.I, K: k)).Where(q => q.X > x[0] && q.X < x[^1]).OrderByDescending(q => q.I).Take(MaxLines).ToArray();
        double[] lx = [.. l.Select(q => q.X)], li = [.. l.Select(q => q.I)];
        var c = lx.Select(a => Enumerable.Range(0, lx.Length).Sum(k => li[k] * Shape(lx[k] - a))).ToArray(); // その位置での計算の高さ (近い線を足し合わせる)
        var h = lx.Select(a => Covered(a) ? Height(a, Half(a)) : double.PositiveInfinity).ToArray(); // 測っていない所では、無いとは言えない
        var p = peaks.Select(a => { double best = 0; for (int j = 0; j < lx.Length; j++) if (Math.Abs(lx[j] - a) <= Half(a)) best = Math.Max(best, c[j]); return best; }).ToArray();
        return new Model([.. l.Select(q => q.K)], lx, li, h, c, p);
    }

    /// <summary>整合度 (0〜1): 候補の尺度 s を動かして、{検索に用いたピークの高さのうち説明できた分 − Penalty × 計算が実測を超えた分} / 検索に用いたピークの高さ の最大。
    /// s について上に凸の折れ線なので、折れ点だけを調べる (計算が実測を超えてはならないとしたときの s の上限は、Johnson・Vand (1967) の最大の濃度に当たる)</summary>
    public (double Agreement, double Scale) Agree((double D, double I)[] lines, double scale)
    {
        return lines.Length == 0 || !Usable ? (double.NaN, 0) : Best(MakeModel(lines, scale), heights.Sum());
    }

    /// <summary>without (2θ) を指定すると、その近く (半値幅の 1.5 倍) のピークと線を除いて求める</summary>
    private (double Agreement, double Scale) Best(Model m, double sum, double without = double.NaN)
    {
        bool near(double a) => Math.Abs(a - without) < 1.5 * Fwhm;
        double best = 0, at = 0;
        void Try(double s)
        {
            double e = 0;
            for (int p = 0; p < heights.Length; p++)
                if (!near(peaks[p])) e += Math.Min(heights[p], s * m.P[p]);
            for (int j = 0; j < m.X.Length && e > best; j++)
                if (!near(m.X[j]) && Margin * s * m.I[j] - m.H[j] - 3 * noise[At(m.X[j])] is > 0 and var over) e -= Penalty * over;
            if (e > best) (best, at) = (e, s);
        }
        for (int p = 0; p < heights.Length; p++)
            if (m.P[p] > 0 && !near(peaks[p])) Try(heights[p] / m.P[p]);
        for (int j = 0; j < m.X.Length; j++)
            if (m.I[j] > 0 && double.IsFinite(m.H[j]) && !near(m.X[j])) Try((m.H[j] + 3 * noise[At(m.X[j])]) / (Margin * m.I[j]));
        return (best / sum, at);
    }

    /// <summary>線ごとの判定。あるはずの高さに実測が届かなければ Absent、その位置に独立した山があり、高さが 2 倍までなら Present、ほか (混み合っている・弱い) は Undecided。
    /// 実測は、ピークとして分離できるかに関わらず、その位置の高さで見る (混み合った所は高さがあるので Absent にならない)。
    /// 「あるはずの高さ」の尺度は、次の 2 つの小さい方 (片方だけでは、ほかの相の分まで見込んで、本当の線を Absent にしやすい):
    /// 検索に用いたピークとの比の下側 1/4 と、その線と近くの線を除いて整合度が最大になる尺度 (除かないと、無い線が尺度をその線の折れ点まで押し下げて、無いと言えなくなる)</summary>
    public (double D, double I, LineState State)[] Classify((double D, double I)[] lines, double scale)
    {
        var states = new LineState[lines.Length];
        if (lines.Length > 0 && Usable)
        {
            var m = MakeModel(lines, scale);
            var ratios = peaks.Select((_, p) => m.P[p] > 0.02 ? heights[p] / m.P[p] : double.NaN).Where(double.IsFinite).OrderBy(r => r).ToArray();
            var s = ratios.Length == 0 ? 0 : ratios[(ratios.Length - 1) / 4];
            var sum = heights.Sum();
            for (int j = 0; j < m.X.Length; j++)
            {
                double sg = noise[At(m.X[j])], sl = heights.Length > 1 ? Math.Min(s, Best(m, sum, m.X[j]).Scale) : s; // ピークが 1 本だけなら、除くと決められない
                states[m.Index[j]] = sl * m.I[j] >= 4 * sg && m.H[j] + 3 * sg < Margin * sl * m.I[j] ? LineState.Absent
                    : s * m.I[j] >= 4 * sg && IsTop(m.X[j]) && m.H[j] < 2 * s * m.C[j] && m.H[j] + 3 * sg >= Margin * Math.Min(s, sl) * m.I[j] ? LineState.Present : LineState.Undecided;
            }
        }
        return [.. lines.Select((q, k) => (q.D, q.I, states[k]))];
    }

    /// <summary>a の窓の中に、独立した山の頂点があるか</summary>
    private bool IsTop(double a)
    {
        int hw = 1;
        while (hw < 50 && At(a) + hw < x.Length && x[Math.Min(x.Length - 1, At(a) + hw)] - x[At(a)] < Fwhm / 4) hw++;
        for (int i = At(a - Half(a)), e = At(a + Half(a)); i <= e; i++)
        {
            if (Math.Abs(x[i] - a) > Half(a)) continue;
            if (net[i] < 4 * noise[i]) continue;
            bool ok = true;
            for (int k = 1; k <= hw && ok; k++) ok = net[i] >= net[Math.Max(0, i - k)] && net[i] >= net[Math.Min(net.Length - 1, i + k)];
            if (ok) return true;
        }
        return false;
    }
}

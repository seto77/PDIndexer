using Crystallography;
using System;
using System.Linq;

namespace PDIndexer;

/// <summary>261201Cl 追加: データベース (cdb4) の回折線の符号 (Crystal2 の lineD・lineI)。
/// 位置: d = LineD0 × exp(符号 / LineKD)、d の大きい順。強度: m|F|²d² を登録の最大で割った値 = LineKI^(−符号)。LP を含まないので、どの波長でも使える</summary>
internal static class PowderLines
{
    public const double Step = Crystal.LineKD;

    /// <summary>強度の符号 → 相対値</summary>
    public static readonly float[] Strength = [.. Enumerable.Range(0, 256).Select(i => (float)Crystal2.LineToIntensity((byte)i))];

    public static double Code(double d) => Math.Log(d / Crystal.LineD0) * Step;
    public static double Spacing(double code) => Crystal.LineD0 * Math.Exp(code / Step);

    /// <summary>登録の線として使えるか (長さが揃い、多すぎず、d の大きい順)</summary>
    public static bool Valid(ushort[] d, byte[] intensity)
    {
        if (d == null || intensity == null || d.Length == 0 || d.Length != intensity.Length || d.Length > 1000) return false;
        for (int j = 1; j < d.Length; j++)
            if (d[j] >= d[j - 1]) return false;
        return true;
    }
}

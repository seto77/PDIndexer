using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace PDIndexer;

/// <summary>261201Cl 追加: エネルギー分散の検出器の較正履歴ファイル (テキスト) の読み取り (画面に依存しない)。
/// <code>
/// [May 2025]
/// a0_d1 = 12.0
/// a1_d1 = 40.15
/// a2_d1 = -7.2E-06
/// </code>
/// E (eV) = a0 + a1·n + a2·n² (n はチャンネル)。dN は、測定の側の検出器の呼び名で、nxs の channelNN の番号とは限らない (対応は FormCalibrationHistory で選ぶ)。1 か所でも読めないところがあれば、全体を使わない (壊れた新しい較正を飛ばして、古い較正を黙って使わないため)</summary>
internal static partial class CalibrationHistory
{
    /// <summary>見出し 1 つ分。Coefficients は、dN の N から [a0, a1, a2] を引く</summary>
    internal record Block(string Heading, SortedDictionary<int, double[]> Coefficients);

    /// <summary>初めて使うときの対応 (channelNN → dN)。この形のファイルを使っている PETRA-III P61B では、d1 が channel01、d2 が channel00
    /// (2 台の角度が分かっている nxs の回折線の位置と、channel ごとに分かっている係数から確かめた)</summary>
    internal static int DefaultNumber(int channel) => channel switch { 0 => 2, 1 => 1, _ => channel + 1 };

    [GeneratedRegex(@"^a([0-2])_d([1-9][0-9]{0,3})\s*=\s*(\S+)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex AssignmentRegex();

    /// <summary>UTF-8 (BOM の有無は問わない) か、BOM 付きの UTF-16。ファイルに書かれた順に返す。読めないときは、行番号の付いた FormatException</summary>
    internal static List<Block> Parse(byte[] bytes)
    {
        string text;
        try
        {
            Encoding encoding = bytes is [0xFF, 0xFE, ..] ? new UnicodeEncoding(false, true, true) : bytes is [0xFE, 0xFF, ..] ? new UnicodeEncoding(true, true, true) : new UTF8Encoding(true, true);
            text = encoding.GetString(bytes).TrimStart('﻿');
        }
        catch (DecoderFallbackException) { throw new FormatException("UTF-8 / UTF-16"); }

        var blocks = new List<Block>();
        var values = new Dictionary<(int Block, int Detector, int Order), (double Value, int Line)>();
        var lines = text.Split('\n');
        FormatException error(int line, string content) => new($"{line + 1}: {content}");
        for (int i = 0; i < lines.Length; i++)
        {
            var line = Regex.Replace(lines[i].TrimEnd('\r'), @"(^|\s)[#;].*$", "").Trim(); // # と ; は、行の頭か空白の後ろなら注釈
            if (line == "") continue;
            if (line.StartsWith('['))
            {
                var heading = line.EndsWith(']') ? line[1..^1].Trim() : "";
                if (heading == "" || blocks.Any(b => b.Heading.Equals(heading, StringComparison.OrdinalIgnoreCase))) throw error(i, line); // 空・重複
                blocks.Add(new Block(heading, []));
                continue;
            }
            var m = AssignmentRegex().Match(line);
            if (blocks.Count == 0 || !m.Success || !double.TryParse(m.Groups[3].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) || !double.IsFinite(value))
                throw error(i, line);
            var key = (blocks.Count - 1, int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture), int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture));
            if (!values.TryAdd(key, (value, i))) throw error(i, line); // 重複
        }
        if (blocks.Count == 0) throw new FormatException("[...]");
        foreach (var g in values.GroupBy(v => (v.Key.Block, v.Key.Detector)))
        {
            var block = blocks[g.Key.Block];
            if (g.Count() != 3) // 3 つ揃っていない
                throw new FormatException($"[{block.Heading}] {string.Join(", ", Enumerable.Range(0, 3).Where(k => !values.ContainsKey((g.Key.Block, g.Key.Detector, k))).Select(k => $"a{k}_d{g.Key.Detector}"))}");
            block.Coefficients[g.Key.Detector] = [.. g.OrderBy(v => v.Key.Order).Select(v => v.Value.Value)];
        }
        return blocks;
    }
}

using Crystallography;
using System.Collections.Generic;
using System.Linq;

namespace PDIndexer;

/// <summary>261201Cl 追加: プロファイルどうしの演算・ピーク除去・書き出しに使う、リニア強度の作業用の複製。元のプロファイルと画面の表示には触らない</summary>
internal static class LinearProfiles
{
    /// <summary>inputs を、いまの横軸・CPS の設定のまま、リニア強度に変換した複製を作る。背景に他のプロファイルを参照しているものは、参照先から順に変換する。
    /// 参照が循環している・参照先が一覧に無い (pdi2 に保存された曲線や、削除したプロファイル。どの軸の値か分からない)・変換できないときは、作らずに理由を返す</summary>
    internal static bool TryCreate(IReadOnlyList<DiffractionProfile2> all, IReadOnlyList<DiffractionProfile2> inputs, HorizontalAxisProperty axis,
        out Dictionary<DiffractionProfile2, DiffractionProfile2> result, out string reason)
    {
        var owners = Owners(all);
        var done = new Dictionary<DiffractionProfile2, DiffractionProfile2>(ReferenceEqualityComparer.Instance);
        var path = new List<DiffractionProfile2>();
        string error = null;

        DiffractionProfile2 visit(DiffractionProfile2 d)
        {
            if (done.TryGetValue(d, out var copy)) return copy;
            if (path.Contains(d))
            {
                var names = string.Join(" → ", path.Skip(path.IndexOf(d)).Append(d).Select(q => q.Name));
                error = Localization.Loc(en: $"The background references form a loop: {names}", ja: $"背景の参照が循環しています: {names}");
                return null;
            }
            path.Add(d);
            copy = (DiffractionProfile2)d.Clone();
            copy.IsLogIntensity = false;
            if (UsesReference(d))
            {
                if (!owners.TryGetValue(d.BackgroundReferrenceProfile, out var owner))
                {
                    error = Localization.Loc(
                        en: $"The background reference of {d.Name} is not in the profile list. Please select the reference again, or turn off the background subtraction.",
                        ja: $"{d.Name} の背景の参照先がプロファイルの一覧にありません。参照先を選び直すか、背景の差し引きをオフにしてください。");
                    return null;
                }
                if (visit(owner) is not { } reference) return null;
                copy.BackgroundReferrenceProfile = reference.Profile;
            }
            try { copy.SetConvertedProfile(axis); }
            catch (System.Exception ex)
            {
                error = Localization.Loc(en: $"{d.Name} could not be converted: {ex.Message}", ja: $"{d.Name} を変換できません: {ex.Message}");
                return null;
            }
            path.RemoveAt(path.Count - 1);
            return done[d] = copy;
        }

        foreach (var d in inputs)
            if (visit(d) == null)
            {
                (result, reason) = (null, error);
                return false;
            }
        (result, reason) = (done, null);
        return true;
    }

    /// <summary>背景に他のプロファイルを参照しているものが、参照先より後になるように並べ替える (循環しているところは元の順)</summary>
    internal static List<DiffractionProfile2> InReferenceOrder(IReadOnlyList<DiffractionProfile2> all)
    {
        var owners = Owners(all);
        var visited = new HashSet<DiffractionProfile2>(ReferenceEqualityComparer.Instance);
        var list = new List<DiffractionProfile2>(all.Count);
        void visit(DiffractionProfile2 d)
        {
            if (!visited.Add(d)) return;
            if (UsesReference(d) && owners.TryGetValue(d.BackgroundReferrenceProfile, out var owner)) visit(owner);
            list.Add(d);
        }
        foreach (var d in all) visit(d);
        return list;
    }

    /// <summary>背景として source を (直接または間接に) 参照しているものを、変換する順に返す (source 自身は含まない)</summary>
    internal static List<DiffractionProfile2> Dependents(IReadOnlyList<DiffractionProfile2> all, DiffractionProfile2 source)
    {
        var changed = new HashSet<Profile>(ReferenceEqualityComparer.Instance) { source.Profile };
        var list = new List<DiffractionProfile2>();
        foreach (var d in InReferenceOrder(all))
            if (!ReferenceEquals(d, source) && UsesReference(d) && changed.Contains(d.BackgroundReferrenceProfile))
            {
                changed.Add(d.Profile);
                list.Add(d);
            }
        return list;
    }

    /// <summary>d の背景の参照を順にたどって、d 自身に戻るとき、d を参照しているものを返す (循環していなければ null)</summary>
    internal static DiffractionProfile2 LoopedBy(IReadOnlyList<DiffractionProfile2> all, DiffractionProfile2 d)
    {
        var owners = Owners(all);
        var visited = new HashSet<DiffractionProfile2>(ReferenceEqualityComparer.Instance);
        for (var q = d; UsesReference(q) && visited.Add(q) && owners.TryGetValue(q.BackgroundReferrenceProfile, out var next); q = next)
            if (ReferenceEquals(next, d))
                return q;
        return null;
    }

    /// <summary>背景として source を、直接に参照しているもの</summary>
    internal static List<DiffractionProfile2> Referrers(IReadOnlyList<DiffractionProfile2> all, DiffractionProfile2 source)
        => [.. all.Where(d => !ReferenceEquals(d, source) && UsesReference(d) && ReferenceEquals(d.BackgroundReferrenceProfile, source.Profile))];

    private static bool UsesReference(DiffractionProfile2 d) => d.SubtractBackground && d.BgMode == BackgroundMode.ReferrenceProfile && d.BackgroundReferrenceProfile != null;

    private static Dictionary<Profile, DiffractionProfile2> Owners(IReadOnlyList<DiffractionProfile2> all)
    {
        var owners = new Dictionary<Profile, DiffractionProfile2>(ReferenceEqualityComparer.Instance);
        foreach (var d in all)
            owners.TryAdd(d.Profile, d);
        return owners;
    }
}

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
                error = Localization.Loc(en: $"The background references form a loop: {names}", ja: $"背景の参照が循環しています: {names}",
                    de: $"Die Untergrundreferenzen bilden eine Schleife: {names}", fr: $"Les références de fond forment une boucle : {names}", es: $"Las referencias de fondo forman un bucle: {names}",
                    pt: $"As referências de fundo formam um ciclo: {names}", it: $"I riferimenti del fondo formano un ciclo: {names}", ru: $"Ссылки на фон образуют цикл: {names}",
                    zhHans: $"背景的参考形成了循环: {names}", zhHant: $"背景的參考形成了循環: {names}", ko: $"배경의 참조가 순환합니다: {names}");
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
                        ja: $"{d.Name} の背景の参照先がプロファイルの一覧にありません。参照先を選び直すか、背景の差し引きをオフにしてください。",
                        de: $"Die Untergrundreferenz von {d.Name} ist nicht in der Profilliste. Bitte die Referenz neu auswählen oder den Untergrundabzug ausschalten.", fr: $"La référence de fond de {d.Name} n'est pas dans la liste des profils. Veuillez la sélectionner à nouveau ou désactiver la soustraction du fond.", es: $"La referencia de fondo de {d.Name} no está en la lista de perfiles. Selecciónela de nuevo o desactive la sustracción del fondo.",
                        pt: $"A referência de fundo de {d.Name} não está na lista de perfis. Selecione-a novamente ou desative a subtração de fundo.", it: $"Il riferimento del fondo di {d.Name} non è nell'elenco dei profili. Selezionarlo di nuovo o disattivare la sottrazione del fondo.", ru: $"Опорного фона для {d.Name} нет в списке профилей. Выберите его снова или отключите вычитание фона.",
                        zhHans: $"{d.Name} 的背景参考不在谱图列表中。请重新选择参考，或关闭背景扣除。", zhHant: $"{d.Name} 的背景參考不在譜圖清單中。請重新選擇參考，或關閉背景扣除。", ko: $"{d.Name}의 배경 참조가 프로파일 목록에 없습니다. 참조를 다시 선택하거나 배경 빼기를 끄십시오.");
                    return null;
                }
                if (visit(owner) is not { } reference) return null;
                copy.BackgroundReferrenceProfile = reference.Profile;
            }
            try { copy.SetConvertedProfile(axis); }
            catch (System.Exception ex)
            {
                error = Localization.Loc(en: $"{d.Name} could not be converted: {ex.Message}", ja: $"{d.Name} を変換できません: {ex.Message}",
                    de: $"{d.Name} konnte nicht umgerechnet werden: {ex.Message}", fr: $"{d.Name} n'a pas pu être converti : {ex.Message}", es: $"No se pudo convertir {d.Name}: {ex.Message}",
                    pt: $"Não foi possível converter {d.Name}: {ex.Message}", it: $"Impossibile convertire {d.Name}: {ex.Message}", ru: $"Не удалось преобразовать {d.Name}: {ex.Message}",
                    zhHans: $"无法换算 {d.Name}: {ex.Message}", zhHant: $"無法換算 {d.Name}: {ex.Message}", ko: $"{d.Name}을(를) 변환할 수 없습니다: {ex.Message}");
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

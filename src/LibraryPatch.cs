using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.UI;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Screens.CardLibrary;

namespace slay_the_spire2_original_card_maker;

/// <summary>
/// 図鑑（カードライブラリ）にオリジナルカードを出す（2026-12-17）。
///
/// 図鑑は `_Ready` で ModelDb.AllCards（Preload 時点のプールの中身で固定）から一覧を作り、
/// 「プールの GetUnlockedCards に無い札 = ロック中」「Progress.DiscoveredCards に無い札 = ???」にする。
/// オリジナルカードは切替がオフだとプールから外れていて一覧にも無く、オンでもランで見るまで ??? のままなので、
///   1. `_Ready` の後で、無い札を同じプールの札の末尾に足す（切替に関係なく常に並ぶ。ゲーム進行には影響しない。
///      ModelDb.AllCards を読むのは図鑑・統計画面・開発コンソールだけ）
///   2. `GetCardVisibility` でオリジナルカードは常に Visible（ロックも ??? もしない）
/// </summary>
[HarmonyPatch(typeof(NCardLibraryGrid), "_Ready")]
internal static class LibraryGridReadyPatch
{
    private static readonly AccessTools.FieldRef<NCardLibraryGrid, List<CardModel>> AllCardsRef =
        AccessTools.FieldRefAccess<NCardLibraryGrid, List<CardModel>>("_allCards");

    private static void Postfix(NCardLibraryGrid __instance)
    {
        try
        {
            List<CardModel> list = AllCardsRef(__instance);
            var present = new HashSet<ModelId>(list.Select(c => c.Id));
            int added = 0;
            foreach (CardModel card in CardRegistry.CanonicalCards())
            {
                if (present.Contains(card.Id)) continue;
                CardPoolModel? pool = SafePool(card);
                int at = pool == null ? -1 : list.FindLastIndex(c => ReferenceEquals(SafePool(c), pool));
                list.Insert(at >= 0 ? at + 1 : list.Count, card);
                present.Add(card.Id);
                added++;
            }
            if (added > 0) Log.Info($"[slay_the_spire2_original_card_maker] card library: added {added} original cards to the list");
        }
        catch (Exception e)
        {
            Log.Warn($"[slay_the_spire2_original_card_maker] card library list patch failed: {e.Message}");
        }
    }

    private static CardPoolModel? SafePool(CardModel c)
    {
        try { return c.Pool; } catch { return null; }
    }
}

[HarmonyPatch(typeof(NCardLibraryGrid), "GetCardVisibility")]
internal static class LibraryVisibilityPatch
{
    private static void Postfix(CardModel card, ref ModelVisibility __result)
    {
        if (card is DoodCardBase) __result = ModelVisibility.Visible;
    }
}

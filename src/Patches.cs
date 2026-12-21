using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;
using MegaCrit.Sts2.Core.Runs;

namespace slay_the_spire2_original_card_maker;

/// <summary>
/// 文言の差し込み。LocManager は言語を読むたびに新しいテーブルの辞書を作って SetLanguageInternal に渡すので、
/// その**前**（Prefix）に cards と main_menu_ui へ自分のエントリを MergeWith する。初回の読み込みも言語の切り替えも同じ道を通る。
/// </summary>
[HarmonyPatch(typeof(LocManager), "SetLanguageInternal")]
internal static class LocPatch
{
    private static void Prefix(string language, Dictionary<string, LocTable> tables)
    {
        try
        {
            if (tables.TryGetValue("cards", out var cards)) cards.MergeWith(CardText.BuildCardEntries(language, tables));
            if (tables.TryGetValue("main_menu_ui", out var menu)) menu.MergeWith(UiText.Entries(language));
        }
        catch (Exception e)
        {
            Log.Warn($"[slay_the_spire2_original_card_maker] loc merge failed for {language}: {e.Message}");
        }
    }
}

/// <summary>券面の絵。Portrait / BigPortrait の getter は virtual でないので、ここで差し替える（絵が無ければゲームの絵なし用のまま）。</summary>
[HarmonyPatch(typeof(CardModel), nameof(CardModel.Portrait), MethodType.Getter)]
internal static class PortraitPatch
{
    private static void Postfix(CardModel __instance, ref Texture2D __result)
    {
        if (__instance is DoodCardBase d && ArtCache.TryGet(d.Def, big: false, out var tex)) __result = tex;
    }
}

[HarmonyPatch(typeof(CardModel), nameof(CardModel.BigPortrait), MethodType.Getter)]
internal static class BigPortraitPatch
{
    private static void Postfix(CardModel __instance, ref Texture2D __result)
    {
        if (__instance is DoodCardBase d && ArtCache.TryGet(d.Def, big: true, out var tex)) __result = tex;
    }
}

/// <summary>
/// プールの門。オリジナルカードがオフ（メニューの設定、またはオフで始めたラン）のときは、プールの AllCards からオリジナルカードを外す。
/// 報酬・店・変化・戦闘中の生成はすべて CardPoolModel.GetUnlockedCards → AllCards を通るので、ここ 1 か所で足りる。
/// プールは結果を配列で持っているので、同じ配列なら前回の絞り込みを使い回す。
/// </summary>
[HarmonyPatch(typeof(CardPoolModel), nameof(CardPoolModel.AllCards), MethodType.Getter)]
internal static class PoolGate
{
    private static readonly Dictionary<CardPoolModel, (IEnumerable<CardModel> Source, CardModel[] Filtered)> Cache = new(ReferenceEqualityComparer.Instance);

    private static void Postfix(CardPoolModel __instance, ref IEnumerable<CardModel> __result)
    {
        if (CardRegistry.Count == 0 || RunGate.CustomCardsActive) return;
        lock (Cache)
        {
            if (Cache.TryGetValue(__instance, out var c) && ReferenceEquals(c.Source, __result))
            {
                __result = c.Filtered;
                return;
            }
            var source = __result;
            var filtered = source.Where(card => card is not DoodCardBase).ToArray();
            Cache[__instance] = (source, filtered);
            __result = filtered;
        }
    }
}

/// <summary>ランの開始・再開（新規も再開も InitializeShared を通る）。</summary>
[HarmonyPatch(typeof(RunManager), "InitializeShared")]
internal static class RunInitPatch
{
    private static void Postfix(RunManager __instance, long startTime, long runTime, int numReloads)
    {
        RunGate.OnRunInitialized(__instance, startTime, runTime, numReloads);
    }
}

/// <summary>メインメニューに「オリジナルカード: オン/オフ」のボタンを足す。</summary>
[HarmonyPatch(typeof(NMainMenu), "_Ready")]
internal static class MainMenuPatch
{
    private static void Postfix(NMainMenu __instance)
    {
        try
        {
            MainMenuToggle.Install(__instance);
        }
        catch (Exception e)
        {
            Log.Warn($"[slay_the_spire2_original_card_maker] main menu button failed: {e.Message}");
        }
    }
}

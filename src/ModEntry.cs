using HarmonyLib;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Modding;

namespace slay_the_spire2_original_card_maker;

/// <summary>
/// mod の入口。ゲームの mod ローダーが <see cref="ModInitializerAttribute"/> の付いた型を探し、指定した静的メソッドを呼ぶ。
///
/// 呼ばれるのは ModManager.Initialize の中（OneTimeInitialization.ExecuteVeryEarly）で、
/// LocManager.Initialize → ModelDb.Init → ModelIdSerializationCache.Init → ModelDb.InitIds → … → ModelDb.Preload の**前**。
/// だからここで ModelDb.Inject した型は、ゲーム自身の型と同じ流れで ID・ネット ID・プールに乗る
/// （ModHelper.AddModelToPool は Preload でプールが凍る前に呼ばないと例外になる）。
///
/// 流れ: 設定 → カードの束（キャッシュ。無い／古ければ短い同期取得）→ 札ごとに型を作って登録 → Harmony → 背景で次回分の取得と絵の取得。
/// </summary>
[ModInitializer(nameof(Initialize))]
public static class ModEntry
{
    public const string ModId = "slay_the_spire2_original_card_maker";
    public const string HarmonyId = "gg.dood.sts2.customcards";
    public const string Version = "0.3.0";

    public static void Initialize()
    {
        try
        {
            ModConfig.Load();
            CardStore.LoadAtStartup();
            int registered = CardRegistry.RegisterAll(CardStore.Cards);
            new Harmony(HarmonyId).PatchAll(typeof(ModEntry).Assembly);
            CardStore.RefreshInBackground();
            Log.Info($"[slay_the_spire2_original_card_maker] v{Version} loaded. cards={registered} enabled={ModConfig.Enabled} consent={ModConfig.ConsentAccepted} fetch={ModConfig.Fetch} data=user://dood_custom_cards/");
        }
        catch (Exception e)
        {
            Log.Error($"[slay_the_spire2_original_card_maker] initialize failed: {e}");
        }
    }
}

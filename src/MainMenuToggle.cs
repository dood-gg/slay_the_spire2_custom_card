using System.Reflection;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Multiplayer;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;

namespace slay_the_spire2_original_card_maker;

/// <summary>
/// メインメニューの文字ボタン列（%MainMenuTextButtons）に「オリジナルカード: オン/オフ」を足す。
///
/// - 既存の「設定」ボタン（NMainMenuTextButton。シーンから生成）を Duplicate して、文言だけ main_menu_ui の自分のキーにする
///   （SetLocalization）。シグナルは複製しない（設定画面を開く接続を引き継がないため）。
/// - 初めてオンにするときは NGenericPopup で同意を取る（投稿者の絵と本文を取り込むこと・統計の対象外になること）。
///   「いいえ」ならオフのまま。
/// - 切り替えは設定ファイルに書くだけ。効くのは次に始めるラン（RunGate）。
/// - ゲームパッドのフォーカス移動（MainMenuButtons の配列）には入らない。マウスとキーボードのクリックで使う。
/// </summary>
internal static class MainMenuToggle
{
    // mod の id から作る（改名のたびに書き換える literal を増やさない）
    private const string NodeName = ModEntry.ModId + "Button";
    private static readonly MethodInfo? FocusedMethod = AccessTools.Method(typeof(NMainMenu), "MainMenuButtonFocused");
    private static readonly MethodInfo? UnfocusedMethod = AccessTools.Method(typeof(NMainMenu), "MainMenuButtonUnfocused");
    private static bool _busy;

    public static void Install(NMainMenu menu)
    {
        Control? container = menu.GetNodeOrNull<Control>("%MainMenuTextButtons") ?? menu.GetNodeOrNull<Control>("MainMenuTextButtons");
        if (container == null)
        {
            Log.Warn("[slay_the_spire2_original_card_maker] MainMenuTextButtons not found; no toggle button");
            return;
        }
        if (container.GetNodeOrNull(NodeName) != null) return;
        var settings = container.GetNodeOrNull<NMainMenuTextButton>("SettingsButton");
        if (settings == null)
        {
            Log.Warn("[slay_the_spire2_original_card_maker] SettingsButton not found; no toggle button");
            return;
        }
        Node? quit = container.GetNodeOrNull<Node>("QuitButton");

        // シグナルは引き継がない（1 = Signals）。Groups 2・Scripts 4・UseInstantiation 8 は引き継ぐ
        var button = (NMainMenuTextButton)settings.Duplicate((int)(Node.DuplicateFlags.Groups | Node.DuplicateFlags.Scripts | Node.DuplicateFlags.UseInstantiation));
        button.Name = NodeName;
        container.AddChild(button);
        if (quit != null) container.MoveChild(button, quit.GetIndex());
        RefreshLabel(button);

        button.Connect(NClickableControl.SignalName.Released, Callable.From((NButton _) => OnPressed(button)));
        if (FocusedMethod != null)
        {
            button.Connect(NClickableControl.SignalName.Focused, Callable.From((NMainMenuTextButton b) =>
                Callable.From(() => { try { FocusedMethod.Invoke(menu, new object[] { b }); } catch { } }).CallDeferred()));
        }
        if (UnfocusedMethod != null)
        {
            button.Connect(NClickableControl.SignalName.Unfocused, Callable.From((NMainMenuTextButton b) =>
            {
                try { UnfocusedMethod.Invoke(menu, new object[] { b }); } catch { }
            }));
        }
        Log.Info($"[slay_the_spire2_original_card_maker] main menu toggle installed (enabled={ModConfig.Enabled}, cards={CardRegistry.Count})");
    }

    private static void RefreshLabel(NMainMenuTextButton button)
    {
        try
        {
            button.SetLocalization(ModConfig.Enabled ? UiText.KeyOn : UiText.KeyOff);
        }
        catch (Exception e)
        {
            Log.Warn($"[slay_the_spire2_original_card_maker] toggle label failed: {e.Message}");
        }
    }

    private static async void OnPressed(NMainMenuTextButton button)
    {
        if (_busy) return;
        _busy = true;
        try
        {
            if (ModConfig.Enabled)
            {
                ModConfig.Enabled = false;
                ModConfig.Save();
                RefreshLabel(button);
                Log.Info("[slay_the_spire2_original_card_maker] original cards: off (applies to the next run)");
                return;
            }
            if (!ModConfig.ConsentAccepted)
            {
                bool yes = await Confirm(UiText.KeyConsentTitle, UiText.KeyConsentBody, UiText.KeyConsentYes, "GENERIC_POPUP.cancel");
                if (!yes) return;
                ModConfig.ConsentAccepted = true;
            }
            ModConfig.Enabled = true;
            ModConfig.Save();
            RefreshLabel(button);
            Log.Info("[slay_the_spire2_original_card_maker] original cards: on (applies to the next run)");
            if (CardRegistry.Count == 0)
            {
                await Confirm(UiText.KeyNoCardsTitle, UiText.KeyNoCardsBody, "GENERIC_POPUP.ok", null);
            }
        }
        catch (Exception e)
        {
            Log.Warn($"[slay_the_spire2_original_card_maker] toggle failed: {e.Message}");
        }
        finally
        {
            _busy = false;
        }
    }

    /// <summary>ゲームの汎用ポップアップ（NGenericPopup）で はい/いいえ を聞く。作れなければ true 扱いにしない（false）。</summary>
    private static async Task<bool> Confirm(string titleKey, string bodyKey, string yesKey, string? noKey)
    {
        NGenericPopup? popup = NGenericPopup.Create();
        if (popup == null || NModalContainer.Instance == null)
        {
            Log.Warn("[slay_the_spire2_original_card_maker] popup unavailable");
            return false;
        }
        NModalContainer.Instance.Add(popup);
        return await popup.WaitForConfirmation(
            new LocString("main_menu_ui", bodyKey),
            new LocString("main_menu_ui", titleKey),
            noKey == null ? null : new LocString("main_menu_ui", noKey),
            new LocString("main_menu_ui", yesKey));
    }
}

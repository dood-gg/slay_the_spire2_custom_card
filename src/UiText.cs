namespace slay_the_spire2_original_card_maker;

/// <summary>
/// メインメニューの切替ボタンと同意ポップアップの文言（main_menu_ui テーブルに足す）。
/// 対応は jpn / eng / kor / zhs / zht。ほかの言語は eng。
///
/// 文言はサイトの名前に合わせる: ページ名「オリジナルカードメーカー」（en: Original Card Maker）、
/// 札の呼び名「オリジナルカード」（en: Original Cards。メニューのボタンなので短く）。
/// キー（DOOD_CUSTOM_CARDS.*）は表に足すだけの内部名なので改名に追従しない。
/// </summary>
internal static class UiText
{
    public const string KeyOn = "DOOD_CUSTOM_CARDS.on";
    public const string KeyOff = "DOOD_CUSTOM_CARDS.off";
    public const string KeyConsentTitle = "DOOD_CUSTOM_CARDS.consent_title";
    public const string KeyConsentBody = "DOOD_CUSTOM_CARDS.consent_body";
    public const string KeyConsentYes = "DOOD_CUSTOM_CARDS.consent_yes";
    public const string KeyNoCardsTitle = "DOOD_CUSTOM_CARDS.no_cards_title";
    public const string KeyNoCardsBody = "DOOD_CUSTOM_CARDS.no_cards_body";

    public static Dictionary<string, string> Entries(string language)
    {
        int n = CardRegistry.Count;
        return language switch
        {
            "jpn" => new()
            {
                [KeyOn] = "オリジナルカード: オン",
                [KeyOff] = "オリジナルカード: オフ",
                [KeyConsentTitle] = "オリジナルカードを有効にしますか？",
                [KeyConsentBody] =
                    "dood.gg のオリジナルカードメーカーで利用者が作ったカード（絵と本文）を取り込み、これから始めるランの報酬プールに混ぜます。" +
                    $"いま取り込まれているのは {n} 枚です。\n\n" +
                    "・カードの絵と本文は投稿者が作ったもので、権利は投稿者にあります。dood.gg は投稿時に mod での配布への同意を得ていますが、内容を保証しません。不適切なカードを見つけたら dood.gg へお知らせください。\n" +
                    "・オンで始めたランは統計（slay_the_spire2_pick_assist の送信）の対象外になります。オフで始めたランは今までどおりです。\n" +
                    "・切り替えは次に始めるランから効きます。進行中のランは変わりません。",
                [KeyConsentYes] = "同意して有効にする",
                [KeyNoCardsTitle] = "オリジナルカードがありません",
                [KeyNoCardsBody] = "まだカードを取り込めていません（初回は dood.gg から取り込んだ後の再起動で使えます。通信を止めている場合は取り込めません）。設定はオンのまま保存します。",
            },
            "kor" => new()
            {
                [KeyOn] = "오리지널 카드: 켬",
                [KeyOff] = "오리지널 카드: 끔",
                [KeyConsentTitle] = "오리지널 카드를 켤까요?",
                [KeyConsentBody] =
                    "dood.gg 오리지널 카드 메이커로 플레이어가 만든 카드(그림과 본문)를 가져와, 앞으로 시작하는 런의 카드 보상 풀에 섞습니다. " +
                    $"현재 {n}장이 들어 있습니다.\n\n" +
                    "• 카드의 그림과 본문은 투고자가 만든 것이며 권리는 투고자에게 있습니다. dood.gg는 투고 시 배포 동의를 받지만 내용을 보증하지 않습니다. 부적절한 카드는 dood.gg에 알려 주세요.\n" +
                    "• 켠 상태로 시작한 런은 통계(slay_the_spire2_pick_assist 전송)에서 제외됩니다. 끈 상태로 시작한 런은 그대로입니다.\n" +
                    "• 전환은 다음에 시작하는 런부터 적용됩니다.",
                [KeyConsentYes] = "동의하고 켜기",
                [KeyNoCardsTitle] = "오리지널 카드가 없습니다",
                [KeyNoCardsBody] = "아직 카드를 가져오지 못했습니다(처음에는 dood.gg에서 가져온 뒤 재시작해야 합니다). 설정은 켬으로 저장합니다.",
            },
            "zhs" => new()
            {
                [KeyOn] = "原创卡牌：开",
                [KeyOff] = "原创卡牌：关",
                [KeyConsentTitle] = "启用原创卡牌？",
                [KeyConsentBody] =
                    "从 dood.gg 导入玩家用原创卡牌制作器制作的卡牌（插图与文本），并混入此后开始的游戏的卡牌奖励池。" +
                    $"当前已导入 {n} 张。\n\n" +
                    "• 卡牌的插图与文本由投稿者制作，权利归投稿者所有。dood.gg 在投稿时取得了分发同意，但不对内容作担保。发现不当卡牌请告知 dood.gg。\n" +
                    "• 开启状态下开始的游戏不计入统计（slay_the_spire2_pick_assist 上传）。关闭状态下开始的游戏不受影响。\n" +
                    "• 切换自下一局开始生效。",
                [KeyConsentYes] = "同意并启用",
                [KeyNoCardsTitle] = "没有原创卡牌",
                [KeyNoCardsBody] = "尚未导入卡牌（首次需从 dood.gg 导入后重启游戏）。设置将保存为开启。",
            },
            "zht" => new()
            {
                [KeyOn] = "原創卡牌：開",
                [KeyOff] = "原創卡牌：關",
                [KeyConsentTitle] = "啟用原創卡牌？",
                [KeyConsentBody] =
                    "從 dood.gg 匯入玩家以原創卡牌製作器製作的卡牌（插圖與文字），並混入此後開始的遊戲的卡牌獎勵池。" +
                    $"目前已匯入 {n} 張。\n\n" +
                    "• 卡牌的插圖與文字由投稿者製作，權利歸投稿者所有。dood.gg 於投稿時取得散布同意，但不擔保內容。發現不當卡牌請告知 dood.gg。\n" +
                    "• 開啟狀態下開始的遊戲不計入統計（slay_the_spire2_pick_assist 上傳）。關閉狀態下開始的遊戲不受影響。\n" +
                    "• 切換自下一局開始生效。",
                [KeyConsentYes] = "同意並啟用",
                [KeyNoCardsTitle] = "沒有原創卡牌",
                [KeyNoCardsBody] = "尚未匯入卡牌（首次需自 dood.gg 匯入後重新啟動）。設定將儲存為開啟。",
            },
            _ => new()
            {
                [KeyOn] = "Original Cards: On",
                [KeyOff] = "Original Cards: Off",
                [KeyConsentTitle] = "Enable original cards?",
                [KeyConsentBody] =
                    "Loads cards made by players with the dood.gg Original Card Maker (art and text) and mixes them into the card reward pools of runs you start from now on. " +
                    $"{n} cards are currently loaded.\n\n" +
                    "• Card art and text are made by their authors, who hold the rights. dood.gg collects the authors' consent to distribution but does not vouch for the content. Report inappropriate cards to dood.gg.\n" +
                    "• Runs started with original cards on are excluded from statistics (slay_the_spire2_pick_assist uploads). Runs started with it off are unaffected.\n" +
                    "• The switch applies to the next run you start. A run in progress does not change.",
                [KeyConsentYes] = "Agree and enable",
                [KeyNoCardsTitle] = "No original cards yet",
                [KeyNoCardsBody] = "No cards have been loaded yet (the first time, restart the game after they are fetched from dood.gg; nothing is fetched while network is disabled). The setting is saved as on.",
            },
        };
    }
}

using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace slay_the_spire2_original_card_maker;

/// <summary>
/// データで動くカードの基底。札ごとの型（CardRegistry が Emit で作る）はこれを継承し、コンストラクタで uid を渡すだけ。
///
/// - abstract にしてある。ゲームは mod の DLL にある AbstractModel の**具象**派生型を全部 ModelDb に登録する
///   （ReflectionHelper.GetSubtypesInMods は IsAbstract を除く）ので、基底が具象だと CARD.DOOD_CARD_BASE という札ができてしまう。
/// - Pool / VisualCardPool は色から直接引く。既定の実装はプールの AllCardIds に自分が含まれるかで探すが、
///   オリジナルカードがオフのランでは PoolGate が AllCards から外すので、そのままだと「どのプールにも無い」例外になる。
/// - PortraitPath はゲームの「絵なし」用の絵（MissingPortraitPath）を指す。実際の絵は PortraitPatch が差し替える
///   （Portrait の getter は virtual でないため）。PortraitPngPath は無いパスにして HasPortrait を偽にする。
/// - 本文・題名は LocPatch が cards テーブルに入れる（ENTRY.title / ENTRY.description）。
/// </summary>
public abstract class DoodCardBase : CardModel
{
    internal CardDef Def { get; }
    private readonly EffectPlan _plan;
    private CardPoolModel? _poolCache;

    protected DoodCardBase(string uid)
        : base(PlanOf(uid).Cost, PlanOf(uid).Type, PlanOf(uid).Rarity, PlanOf(uid).Target)
    {
        Def = CardRegistry.Lookup(uid) ?? throw new InvalidOperationException($"unknown custom card {uid}");
        _plan = EffectPlan.For(Def);
    }

    private static EffectPlan PlanOf(string uid)
    {
        var def = CardRegistry.Lookup(uid) ?? throw new InvalidOperationException($"unknown custom card {uid}");
        return EffectPlan.For(def);
    }

    protected override bool HasEnergyCostX => _plan.CostX;

    public override int MaxUpgradeLevel => _plan.HasUpgrade ? 1 : 0;

    public override IEnumerable<CardKeyword> CanonicalKeywords => _plan.Keywords;

    protected override IEnumerable<DynamicVar> CanonicalVars => _plan.CreateVars().ToList();

    public override CardPoolModel Pool => _poolCache ??= ModelDb.GetById<CardPoolModel>(ModelDb.GetId(CardRegistry.PoolTypeFor(Def)));

    public override CardPoolModel VisualCardPool => Pool;

    public override string PortraitPath => MissingPortraitPath;

    public override string BetaPortraitPath => MissingPortraitPath;

    protected override string PortraitPngPath => "res://images/dood_custom_cards/" + Def.Uid + ".png";

    public override bool CanBeGeneratedInCombat => true;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await _plan.Execute(this, choiceContext, cardPlay);
    }

    protected override void OnUpgrade()
    {
        _plan.ApplyUpgrade(this);
    }
}

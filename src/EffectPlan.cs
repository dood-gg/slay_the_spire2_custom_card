using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace slay_the_spire2_original_card_maker;

/// <summary>効果テンプレ 1 件を、ゲームの命令と DynamicVar に写したもの。</summary>
internal sealed class Step
{
    public string Kind = "";
    /// <summary>DynamicVar の名前（本文の {Name:diff()} と同じ）。1 件目は Damage / Block / Cards / Energy / Heal / HpLoss / &lt;Power&gt;Power、2 件目以降は末尾に 2, 3 …</summary>
    public string Var = "";
    /// <summary>回数（ダメージを t 回）。1 回なら null</summary>
    public string? HitVar;
    public bool All;
    public Type? PowerType;
    public int Base;
    public int? Up;
    public int Hits = 1;
    public int? UpHits;
}

/// <summary>
/// サイトの card.effects / keywords / cost を、CardModel のコンストラクタ引数・DynamicVar・OnPlay の命令列・OnUpgrade に翻訳する。
/// テンプレはサイト側（src/lib/card-maker-effects.ts）と 1 対 1:
///   damage(n, t, target) → DamageCmd.Attack(...).WithHitCount(t).Targeting / TargetingAllOpponents
///   block(n)             → CreatureCmd.GainBlock
///   draw(n)              → CardPileCmd.Draw
///   energy(n)            → PlayerCmd.GainEnergy
///   apply(power, n, target) / gain(power, n) → PowerCmd.Apply（敵 1 体・敵全体・自分）
///   heal(n) → CreatureCmd.Heal   loseHp(n) → CreatureCmd.Damage(自分, Unblockable | Unpowered)
/// サイトの Metallicize は STS2 に無い（Plating が後継）ので、そのテンプレは落として記録に残す。
/// </summary>
internal sealed class EffectPlan
{
    public readonly List<Step> Steps = new();
    public readonly List<CardKeyword> Keywords = new();
    public int Cost;
    public bool CostX;
    public CardType Type;
    public CardRarity Rarity;
    public TargetType Target;
    public int? UpCostDelta;
    public bool HasUpgrade;

    private static readonly Dictionary<string, string> PowerTypeNames = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Vulnerable"] = "VulnerablePower",
        ["Weak"] = "WeakPower",
        ["Frail"] = "FrailPower",
        ["Poison"] = "PoisonPower",
        ["Strength"] = "StrengthPower",
        ["Dexterity"] = "DexterityPower",
        ["Focus"] = "FocusPower",
        ["Artifact"] = "ArtifactPower",
        ["Thorns"] = "ThornsPower",
        ["Regen"] = "RegenPower",
        ["Buffer"] = "BufferPower",
        ["Intangible"] = "IntangiblePower",
        ["Plated Armor"] = "PlatingPower",
        ["Plating"] = "PlatingPower",
        ["Vigor"] = "VigorPower",
        ["Ritual"] = "RitualPower",
        ["Barricade"] = "BarricadePower",
    };

    public static Type? ResolvePower(string token)
    {
        if (!PowerTypeNames.TryGetValue(token.Trim(), out var name)) return null;
        return typeof(CardModel).Assembly.GetType("MegaCrit.Sts2.Core.Models.Powers." + name);
    }

    private static readonly Dictionary<string, EffectPlan> Cache = new();

    public static EffectPlan For(CardDef def)
    {
        lock (Cache)
        {
            if (Cache.TryGetValue(def.Uid, out var p)) return p;
            p = Build(def);
            Cache[def.Uid] = p;
            return p;
        }
    }

    private static EffectPlan Build(CardDef d)
    {
        var p = new EffectPlan
        {
            Type = d.CardType switch
            {
                "ATTACK" => CardType.Attack,
                "SKILL" => CardType.Skill,
                "POWER" => CardType.Power,
                "CURSE" => CardType.Curse,
                "STATUS" => CardType.Status,
                _ => CardType.Skill,
            },
            Rarity = d.Rarity switch
            {
                "BASIC" => CardRarity.Basic,
                "COMMON" => CardRarity.Common,
                "UNCOMMON" => CardRarity.Uncommon,
                "RARE" => CardRarity.Rare,
                "CURSE" => CardRarity.Curse,
                "STATUS" => CardRarity.Status,
                _ => CardRarity.Common,
            },
        };
        if (d.Cost == "X") { p.Cost = 0; p.CostX = true; }
        else if (d.Cost != null && int.TryParse(d.Cost, out int c)) p.Cost = c;
        else p.Cost = -1;   // "-"（使用不可）・未設定
        if (p.Cost >= 0 && d.UpCost != null && int.TryParse(d.UpCost, out int uc) && uc != p.Cost) p.UpCostDelta = uc - p.Cost;

        var counts = new Dictionary<string, int>();
        string Name(string baseName)
        {
            int n = counts.GetValueOrDefault(baseName) + 1;
            counts[baseName] = n;
            return n == 1 ? baseName : baseName + n;
        }

        // Curse / Status は下で Target を None に固定するので、敵を狙う効果は噛み合わない
        // （apply は対象 0 体で何も起きないのに券面には文が出る。damage は対象の指定が無いので敵全体に当たる）。
        // ここで落とせば本文にも出ないので券面とゲームが食い違わない。サイトの API も 2026-12-21 から
        // この組み合わせを断るが、配布済みの札と手で置いた cards.json のために受け側でも見る。
        bool noEnemyTarget = p.Type is CardType.Curse or CardType.Status;

        foreach (var e in d.Effects)
        {
            if (noEnemyTarget && e.Kind is "damage" or "apply")
            {
                Log.Warn($"[slay_the_spire2_original_card_maker] '{d.Name}': {e.Kind} on a {p.Type} card has no target; effect skipped");
                continue;
            }
            var s = new Step { Kind = e.Kind, All = e.Str("target", "enemy") == "all", Base = Math.Max(0, e.Int("n", 1)), Up = e.UpInt("n") };
            switch (e.Kind)
            {
                case "damage":
                    s.Var = Name("Damage");
                    s.Hits = Math.Clamp(e.Int("t", 1), 1, 20);
                    s.UpHits = e.UpInt("t");
                    if (s.Hits > 1 || (s.UpHits ?? 1) > 1) s.HitVar = Name("HitCount");
                    break;
                case "block": s.Var = Name("Block"); break;
                case "draw": s.Var = Name("Cards"); break;
                case "energy": s.Var = Name("Energy"); break;
                case "apply":
                case "gain":
                    s.PowerType = ResolvePower(e.Str("power", ""));
                    if (s.PowerType == null)
                    {
                        Log.Warn($"[slay_the_spire2_original_card_maker] '{d.Name}': power '{e.Str("power", "")}' is not in this game; effect skipped");
                        continue;
                    }
                    s.Var = Name(s.PowerType.Name);
                    break;
                case "heal": s.Var = Name("Heal"); break;
                case "loseHp": s.Var = Name("HpLoss"); break;
                default: continue;
            }
            p.Steps.Add(s);
        }

        foreach (string k in d.Keywords)
        {
            if (Enum.TryParse<CardKeyword>(k, out var kw) && kw != CardKeyword.None && !p.Keywords.Contains(kw)) p.Keywords.Add(kw);
        }

        bool enemySingle = p.Steps.Any(s => (s.Kind == "damage" || s.Kind == "apply") && !s.All);
        bool enemyAll = p.Steps.Any(s => (s.Kind == "damage" || s.Kind == "apply") && s.All);
        p.Target = p.Type is CardType.Curse or CardType.Status ? TargetType.None
            : enemySingle ? TargetType.AnyEnemy
            : enemyAll ? TargetType.AllEnemies
            : TargetType.Self;
        p.HasUpgrade = p.Type is not (CardType.Curse or CardType.Status)
            && (p.UpCostDelta != null || p.Steps.Any(s => (s.Up != null && s.Up != s.Base) || (s.UpHits != null && s.UpHits != s.Hits)));
        return p;
    }

    public IEnumerable<DynamicVar> CreateVars()
    {
        foreach (var s in Steps)
        {
            switch (s.Kind)
            {
                case "damage":
                    yield return new DamageVar(s.Var, s.Base, ValueProp.Move);
                    if (s.HitVar != null) yield return new HitCountVar(s.HitVar, s.Hits);
                    break;
                case "block": yield return new BlockVar(s.Var, s.Base, ValueProp.Move); break;
                case "draw": yield return new CardsVar(s.Var, s.Base); break;
                case "energy": yield return new EnergyVar(s.Var, s.Base); break;
                case "apply":
                case "gain":
                    {
                        // PowerVar<T>(string name, decimal amount)。T は実行時にしか決まらないのでリフレクションで作る
                        var t = typeof(PowerVar<>).MakeGenericType(s.PowerType!);
                        yield return (DynamicVar)Activator.CreateInstance(t, s.Var, (decimal)s.Base)!;
                        break;
                    }
                case "heal": yield return new HealVar(s.Var, s.Base); break;
                case "loseHp": yield return new HpLossVar(s.Var, s.Base); break;
            }
        }
    }

    private static PowerModel PowerFor(Type powerType) => ModelDb.GetById<PowerModel>(ModelDb.GetId(powerType));

    public async Task Execute(DoodCardBase card, PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        foreach (var s in Steps)
        {
            switch (s.Kind)
            {
                case "damage":
                    {
                        var cmd = DamageCmd.Attack(card.DynamicVars[s.Var].BaseValue);
                        // 連撃数は命令を出す直前でも留める（CardDef が範囲で丸めているが、強化の差分や将来の経路で
                        // 大きな値が来ても 1 ターンが終わらなくならないように）
                        if (s.HitVar != null) cmd = cmd.WithHitCount(Math.Clamp(card.DynamicVars[s.HitVar].IntValue, 1, 20));
                        cmd = cmd.FromCard(card, cardPlay);
                        cmd = !s.All && cardPlay.Target != null ? cmd.Targeting(cardPlay.Target) : cmd.TargetingAllOpponents(card.CombatState!);
                        await cmd.WithHitFx("vfx/vfx_attack_slash").Execute(choiceContext);
                        break;
                    }
                case "block":
                    await CreatureCmd.GainBlock(card.Owner.Creature, (BlockVar)card.DynamicVars[s.Var], cardPlay);
                    break;
                case "draw":
                    await CardPileCmd.Draw(choiceContext, card.DynamicVars[s.Var].BaseValue, card.Owner);
                    break;
                case "energy":
                    await PlayerCmd.GainEnergy(card.DynamicVars[s.Var].IntValue, card.Owner);
                    break;
                case "apply":
                    {
                        PowerModel power = PowerFor(s.PowerType!);
                        decimal amount = card.DynamicVars[s.Var].BaseValue;
                        IEnumerable<Creature> targets = s.All
                            ? (card.CombatState?.HittableEnemies ?? (IEnumerable<Creature>)Array.Empty<Creature>()).ToList()
                            : cardPlay.Target != null ? new[] { cardPlay.Target } : Array.Empty<Creature>();
                        foreach (var t in targets)
                        {
                            await PowerCmd.Apply(choiceContext, power, t, amount, card.Owner.Creature, card);
                        }
                        break;
                    }
                case "gain":
                    await PowerCmd.Apply(choiceContext, PowerFor(s.PowerType!), card.Owner.Creature, card.DynamicVars[s.Var].BaseValue, card.Owner.Creature, card);
                    break;
                case "heal":
                    await CreatureCmd.Heal(card.Owner.Creature, card.DynamicVars[s.Var].BaseValue);
                    break;
                case "loseHp":
                    await CreatureCmd.Damage(choiceContext, card.Owner.Creature, card.DynamicVars[s.Var].BaseValue,
                        ValueProp.Unblockable | ValueProp.Unpowered | ValueProp.Move, card, cardPlay);
                    break;
            }
        }
    }

    public void ApplyUpgrade(DoodCardBase card)
    {
        foreach (var s in Steps)
        {
            if (s.Up != null && s.Up != s.Base) card.DynamicVars[s.Var].UpgradeValueBy(s.Up.Value - s.Base);
            if (s.HitVar != null && s.UpHits != null && s.UpHits != s.Hits) card.DynamicVars[s.HitVar].UpgradeValueBy(s.UpHits.Value - s.Hits);
        }
        if (UpCostDelta != null) card.EnergyCost.UpgradeBy(UpCostDelta.Value);
    }
}

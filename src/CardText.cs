using System.Text;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;

namespace slay_the_spire2_original_card_maker;

/// <summary>
/// 券面の題名と本文を、ゲームの cards テーブルの形で組む（ENTRY.title / ENTRY.description）。
///
/// 本文は効果テンプレからゲームの公式カードと同じ言い回しで作る。数は {Damage:diff()} のような DynamicVar の参照にするので、
/// 強化の差分色・筋力や脆弱を含めた予告値・エナジーのアイコンはゲーム側が描く。キーワード（廃棄・エセリアル…）は本文に書かない
/// （ゲームが CanonicalKeywords から別に描く）。パワーの名前はその言語の powers テーブルから引く（訳は作らない）。
/// 自由入力の本文は投稿者の言語のまま末尾に付ける（{ } [ ] は書式に当たるので全角に逃がす）。強化後の自由入力（upText）は出せない。
/// 対応は jpn / eng / kor / zhs / zht。ほかの言語は eng の文。
/// </summary>
internal static class CardText
{
    private sealed class Lang
    {
        public string Dmg = "", DmgHits = "", DmgAll = "", DmgAllHits = "", Block = "", Draw = "", Energy = "", Apply = "", ApplyAll = "", Gain = "", Heal = "", Lose = "";
        /// <summary>zhs の 点 / 層 の使い分け（バフの種類で変わる）</summary>
        public Func<string, string>? GainUnit;
    }

    private static readonly Lang Jpn = new()
    {
        Dmg = "{D:diff()}ダメージを与える。", DmgHits = "{D:diff()}ダメージを{H:diff()}回与える。",
        DmgAll = "すべての敵に{D:diff()}ダメージを与える。", DmgAllHits = "すべての敵に{D:diff()}ダメージを{H:diff()}回与える。",
        Block = "{B:diff()}[gold]ブロック[/gold]を得る。", Draw = "カードを{C:diff()}枚引く。", Energy = "{E:energyIcons()}を得る。",
        Apply = "[gold]{P}[/gold]{V:diff()}を付与する。", ApplyAll = "すべての敵に[gold]{P}[/gold]{V:diff()}を付与する。", Gain = "[gold]{P}[/gold]{V:diff()}を得る。",
        Heal = "HPを{HL:diff()}回復する。", Lose = "HPを{L:diff()}失う。",
    };
    private static readonly Lang Eng = new()
    {
        Dmg = "Deal {D:diff()} damage.", DmgHits = "Deal {D:diff()} damage {H:choose(2):twice|{H:diff()} times}.",
        DmgAll = "Deal {D:diff()} damage to ALL enemies.", DmgAllHits = "Deal {D:diff()} damage to ALL enemies {H:choose(2):twice|{H:diff()} times}.",
        Block = "Gain {B:diff()} [gold]Block[/gold].", Draw = "Draw {C:diff()} {C:plural:card|cards}.", Energy = "Gain {E:energyIcons()}.",
        Apply = "Apply {V:diff()} [gold]{P}[/gold].", ApplyAll = "Apply {V:diff()} [gold]{P}[/gold] to ALL enemies.", Gain = "Gain {V:diff()} [gold]{P}[/gold].",
        Heal = "Heal {HL:diff()} HP.", Lose = "Lose {L:diff()} HP.",
    };
    private static readonly Lang Kor = new()
    {
        Dmg = "피해를 {D:diff()} 줍니다.", DmgHits = "피해를 {D:diff()}만큼 {H:choose(2):2번|{H:diff()}번} 줍니다.",
        DmgAll = "모든 적에게 피해를 {D:diff()} 줍니다.", DmgAllHits = "모든 적에게 피해를 {D:diff()}만큼 {H:choose(2):2번|{H:diff()}번} 줍니다.",
        Block = "[gold]방어도[/gold]를 {B:diff()} 얻습니다.", Draw = "카드를 {C:diff()}장 뽑습니다.", Energy = "{E:energyIcons()}를 얻습니다.",
        Apply = "[gold]{P}[/gold]{을} {V:diff()} 부여합니다.", ApplyAll = "모든 적에게 [gold]{P}[/gold]{을} {V:diff()} 부여합니다.", Gain = "[gold]{P}[/gold]{을} {V:diff()} 얻습니다.",
        Heal = "체력을 {HL:diff()} 회복합니다.", Lose = "체력을 {L:diff()} 잃습니다.",
    };
    private static readonly Lang Zhs = new()
    {
        Dmg = "造成{D:diff()}点伤害。", DmgHits = "造成{D:diff()}点伤害{H:choose(2):两次|{H:diff()}次}。",
        DmgAll = "对所有敌人造成{D:diff()}点伤害。", DmgAllHits = "对所有敌人造成{D:diff()}点伤害{H:choose(2):两次|{H:diff()}次}。",
        Block = "获得{B:diff()}点[gold]格挡[/gold]。", Draw = "抽{C:diff()}张牌。", Energy = "获得{E:energyIcons()}。",
        Apply = "给予{V:diff()}层[gold]{P}[/gold]。", ApplyAll = "对所有敌人给予{V:diff()}层[gold]{P}[/gold]。", Gain = "获得{V:diff()}{U}[gold]{P}[/gold]。",
        Heal = "回复{HL:diff()}点生命。", Lose = "失去{L:diff()}点生命。",
        GainUnit = p => p is "StrengthPower" or "DexterityPower" or "FocusPower" or "ThornsPower" or "VigorPower" or "RegenPower" ? "点" : "层",
    };
    private static readonly Lang Zht = new()
    {
        Dmg = "造成 {D:diff()} 點傷害。", DmgHits = "造成 {D:diff()} 點傷害 {H:diff()} 次。",
        DmgAll = "對所有敵人造成 {D:diff()} 點傷害。", DmgAllHits = "對所有敵人造成 {D:diff()} 點傷害 {H:diff()} 次。",
        Block = "獲得 {B:diff()} 點[gold]格擋[/gold]。", Draw = "抽 {C:diff()} 張牌。", Energy = "獲得 {E:energyIcons()}。",
        Apply = "施加 {V:diff()} 層[gold]{P}[/gold]。", ApplyAll = "對所有敵人施加 {V:diff()} 層[gold]{P}[/gold]。", Gain = "獲得 {V:diff()} 層[gold]{P}[/gold]。",
        Heal = "恢復 {HL:diff()} 點生命。", Lose = "失去 {L:diff()} 點生命。",
    };

    private static Lang LangFor(string language) => language switch
    {
        "jpn" => Jpn,
        "kor" => Kor,
        "zhs" => Zhs,
        "zht" => Zht,
        _ => Eng,
    };

    private static readonly Dictionary<string, Dictionary<string, string>> CacheByLanguage = new();

    /// <summary>cards テーブルに足す全エントリ。powers はその言語の powers テーブル（無ければ英語名）。</summary>
    public static Dictionary<string, string> BuildCardEntries(string language, IReadOnlyDictionary<string, LocTable> tables)
    {
        lock (CacheByLanguage)
        {
            if (CacheByLanguage.TryGetValue(language, out var cached)) return cached;
        }
        LocTable? powers = tables.TryGetValue("powers", out var pt) ? pt : null;
        string PowerName(Type t)
        {
            string entry = ModelDb.GetEntry(t);
            try
            {
                string? s = powers?.GetRawText(entry + ".title");
                if (!string.IsNullOrWhiteSpace(s)) return s!;
            }
            catch { /* その言語に無い */ }
            // 英語名: VulnerablePower → Vulnerable
            string n = t.Name;
            return n.EndsWith("Power", StringComparison.Ordinal) ? n[..^5] : n;
        }

        var lang = LangFor(language);
        var dict = new Dictionary<string, string>();
        foreach (var def in CardStore.Cards)
        {
            if (CardRegistry.Lookup(def.Uid) == null) continue;
            var plan = EffectPlan.For(def);
            dict[def.Entry + ".title"] = Sanitize(def.Name);
            dict[def.Entry + ".description"] = Compose(def, plan, lang, PowerName);
        }
        lock (CacheByLanguage) CacheByLanguage[language] = dict;
        return dict;
    }

    private static string Compose(CardDef def, EffectPlan plan, Lang L, Func<Type, string> powerName)
    {
        var lines = new List<string>();
        foreach (var s in plan.Steps)
        {
            string line;
            switch (s.Kind)
            {
                case "damage":
                    line = s.HitVar == null ? (s.All ? L.DmgAll : L.Dmg) : (s.All ? L.DmgAllHits : L.DmgHits);
                    line = line.Replace("{D:", "{" + s.Var + ":");
                    if (s.HitVar != null) line = line.Replace("{H:", "{" + s.HitVar + ":");
                    break;
                case "block": line = L.Block.Replace("{B:", "{" + s.Var + ":"); break;
                case "draw": line = L.Draw.Replace("{C:", "{" + s.Var + ":"); break;
                case "energy": line = L.Energy.Replace("{E:", "{" + s.Var + ":"); break;
                case "apply":
                case "gain":
                    {
                        string p = powerName(s.PowerType!);
                        line = s.Kind == "apply" ? (s.All ? L.ApplyAll : L.Apply) : L.Gain;
                        line = line.Replace("{V:", "{" + s.Var + ":").Replace("{P}", p);
                        if (line.Contains("{U}")) line = line.Replace("{U}", L.GainUnit?.Invoke(s.PowerType!.Name) ?? "");
                        if (line.Contains("{을}")) line = line.Replace("{을}", KoParticle(p, "을", "를"));
                        break;
                    }
                case "heal": line = L.Heal.Replace("{HL:", "{" + s.Var + ":"); break;
                case "loseHp": line = L.Lose.Replace("{L:", "{" + s.Var + ":"); break;
                default: continue;
            }
            lines.Add(line);
        }
        string free = Sanitize(def.Text);
        if (free.Length > 0) lines.Add(free);
        return string.Join("\n", lines);
    }

    /// <summary>韓国語の助詞（을/를）。直前の字に받침（終声）があれば 을。ハングル以外は 를</summary>
    private static string KoParticle(string word, string withBatchim, string without)
    {
        if (string.IsNullOrEmpty(word)) return without;
        int code = word[^1];
        if (code < 0xAC00 || code > 0xD7A3) return without;
        return (code - 0xAC00) % 28 == 0 ? without : withBatchim;
    }

    /// <summary>
    /// SmartFormat の `{ }` と逃がし文字 `\`、BBCode の `[ ]` を全角にする（自由入力をそのまま書式に通さない）。改行は 1 つに。
    /// `\` を残すと `C:\Users` や顔文字がそのまま解析に回る（ゲーム本体の文字列表 723 枚 × 4 言語に `\` は 1 件も無い）。
    /// </summary>
    public static string Sanitize(string s)
    {
        var sb = new StringBuilder(s.Length);
        foreach (char ch in s)
        {
            sb.Append(ch switch { '{' => '｛', '}' => '｝', '[' => '［', ']' => '］', '\\' => '＼', '\r' => ' ', _ => ch });
        }
        return sb.ToString().Trim();
    }

    public static void InvalidateCache()
    {
        lock (CacheByLanguage) CacheByLanguage.Clear();
    }
}

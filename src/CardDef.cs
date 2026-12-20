using System.Text.Json;
using System.Text.RegularExpressions;

namespace slay_the_spire2_custom_card;

/// <summary>効果テンプレの 1 件（サイトの card.effects[]。kind と欄の値、強化後の値）。</summary>
internal sealed class EffectDef
{
    public string Kind = "";
    /// <summary>欄の値。数も文字列で持つ（API は整数か 24 字以内の記号）</summary>
    public Dictionary<string, string> P = new();
    public Dictionary<string, int> Up = new();

    public int Int(string key, int fallback) => P.TryGetValue(key, out var s) && int.TryParse(s, out int v) ? v : fallback;
    public string Str(string key, string fallback) => P.TryGetValue(key, out var s) ? s : fallback;
    public int? UpInt(string key) => Up.TryGetValue(key, out int v) ? v : null;
}

/// <summary>
/// dood.gg のカード作成キットが保存したカード 1 枚（API の custom_cards の行）。
/// 値はサイト／API と同じ英大文字の定数（cardType ATTACK/SKILL/POWER/CURSE/STATUS、cardColor IRONCLAD/…/COLORLESS/CURSE、
/// rarity BASIC/COMMON/UNCOMMON/RARE/CURSE/STATUS、cost "0"〜"5" / "X" / "-"）。
/// ゲーム内 ID は型名から作られる（ModelDb.GetEntry = StringHelper.Slugify(型名)）。
/// 型名を DoodCc + uuid の 32 桁（小文字 hex）にすると、Slugify は Dood と Cc の間にだけ `_` を入れて大文字化するので
/// エントリは DOOD_CC&lt;HEX&gt;、ModelId は CARD.DOOD_CC&lt;HEX&gt; になる。セーブにはこの文字列が残るので変えない。
/// </summary>
internal sealed class CardDef
{
    public string Id = "";
    /// <summary>uuid からハイフンを除いた 32 桁（小文字）</summary>
    public string Uid = "";
    public string Name = "";
    public string Locale = "ja";
    public string CardType = "ATTACK";
    public string CardColor = "IRONCLAD";
    public string Rarity = "COMMON";
    public string? Cost;
    public string? UpCost;
    public string Text = "";
    public string? UpText;
    public List<EffectDef> Effects = new();
    public List<string> Keywords = new();
    public string? ArtUrl;
    public string? Author;
    public int Votes;
    public string? CreatedAt;

    public string TypeName => "DoodCc" + Uid;
    public string Entry => "DOOD_CC" + Uid.ToUpperInvariant();

    private static readonly HashSet<string> Types = new() { "ATTACK", "SKILL", "POWER", "CURSE", "STATUS" };
    private static readonly HashSet<string> Colors = new() { "IRONCLAD", "SILENT", "DEFECT", "NECROBINDER", "REGENT", "COLORLESS", "CURSE" };
    private static readonly HashSet<string> Rarities = new() { "BASIC", "COMMON", "UNCOMMON", "RARE", "CURSE", "STATUS" };
    private static readonly HashSet<string> Costs = new() { "0", "1", "2", "3", "4", "5", "X", "-" };
    private static readonly HashSet<string> Kinds = new() { "damage", "block", "draw", "energy", "apply", "gain", "heal", "loseHp" };
    private static readonly HashSet<string> KeywordNames = new() { "Exhaust", "Ethereal", "Innate", "Retain", "Unplayable", "Eternal" };
    private static readonly Regex UidRe = new("^[0-9a-f]{32}$", RegexOptions.Compiled);
    private static readonly Regex ParamKeyRe = new("^[a-z]{1,12}$", RegexOptions.Compiled);

    /// <summary>API の行（id / name / locale / card / art_url / author_name / votes / created_at）から作る。形が違えば null（呼び手が飛ばす）。</summary>
    public static CardDef? FromJson(JsonElement row, out string? why)
    {
        why = null;
        try
        {
            var d = new CardDef();
            string? id = Str(row, "id")?.Trim().ToLowerInvariant();
            if (id == null || !Guid.TryParse(id, out _)) { why = "id"; return null; }
            d.Id = id;
            d.Uid = id.Replace("-", "");
            if (!UidRe.IsMatch(d.Uid)) { why = "uid"; return null; }
            d.Name = (Str(row, "name") ?? "").Trim();
            if (d.Name.Length == 0) { why = "name"; return null; }
            if (d.Name.Length > 40) d.Name = d.Name[..40];
            d.Locale = (Str(row, "locale") ?? "ja").Trim().ToLowerInvariant();
            d.ArtUrl = Str(row, "art_url");
            if (d.ArtUrl != null && !DoodApi.IsAllowedArtUrl(d.ArtUrl)) d.ArtUrl = null;
            d.Author = Str(row, "author_name");
            d.Votes = row.TryGetProperty("votes", out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out int vi) ? vi : 0;
            d.CreatedAt = Str(row, "created_at");

            if (!row.TryGetProperty("card", out var card) || card.ValueKind != JsonValueKind.Object) { why = "card"; return null; }
            d.CardType = Str(card, "cardType") ?? "";
            d.CardColor = Str(card, "cardColor") ?? "";
            d.Rarity = Str(card, "rarity") ?? "";
            if (!Types.Contains(d.CardType)) { why = "cardType"; return null; }
            if (!Colors.Contains(d.CardColor)) { why = "cardColor"; return null; }
            if (!Rarities.Contains(d.Rarity)) { why = "rarity"; return null; }
            d.Cost = Tok(card, "cost");
            if (d.Cost != null && !Costs.Contains(d.Cost)) { why = "cost"; return null; }
            d.UpCost = Tok(card, "upCost");
            if (d.UpCost != null && !Costs.Contains(d.UpCost)) d.UpCost = null;
            d.Text = (Str(card, "text") ?? "").Trim();
            if (d.Text.Length > 400) d.Text = d.Text[..400];
            d.UpText = Str(card, "upText")?.Trim();

            if (card.TryGetProperty("effects", out var fx) && fx.ValueKind == JsonValueKind.Array)
            {
                foreach (var e in fx.EnumerateArray())
                {
                    if (d.Effects.Count >= 8) break;
                    if (e.ValueKind != JsonValueKind.Object) continue;
                    string kind = Str(e, "kind") ?? "";
                    if (!Kinds.Contains(kind)) continue;
                    var ef = new EffectDef { Kind = kind };
                    if (e.TryGetProperty("p", out var p) && p.ValueKind == JsonValueKind.Object)
                    {
                        foreach (var prop in p.EnumerateObject())
                        {
                            if (!ParamKeyRe.IsMatch(prop.Name)) continue;
                            string? val = prop.Value.ValueKind switch
                            {
                                JsonValueKind.Number => prop.Value.TryGetInt32(out int n) ? n.ToString() : null,
                                JsonValueKind.String => prop.Value.GetString(),
                                _ => null,
                            };
                            if (val != null && val.Length <= 24) ef.P[prop.Name] = val;
                        }
                    }
                    if (e.TryGetProperty("up", out var up) && up.ValueKind == JsonValueKind.Object)
                    {
                        foreach (var prop in up.EnumerateObject())
                        {
                            if (ParamKeyRe.IsMatch(prop.Name) && prop.Value.ValueKind == JsonValueKind.Number && prop.Value.TryGetInt32(out int n)) ef.Up[prop.Name] = n;
                        }
                    }
                    d.Effects.Add(ef);
                }
            }
            if (card.TryGetProperty("keywords", out var kws) && kws.ValueKind == JsonValueKind.Array)
            {
                foreach (var k in kws.EnumerateArray())
                {
                    string? s = k.ValueKind == JsonValueKind.String ? k.GetString() : null;
                    if (s != null && KeywordNames.Contains(s) && !d.Keywords.Contains(s)) d.Keywords.Add(s);
                }
            }
            if (d.Text.Length == 0 && d.Effects.Count == 0 && d.Keywords.Count == 0) { why = "empty"; return null; }
            return d;
        }
        catch (Exception e)
        {
            why = e.Message;
            return null;
        }
    }

    private static string? Str(JsonElement obj, string name) =>
        obj.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    /// <summary>"1" でも 1 でも "1" にする（cost / upCost）。null・空は null</summary>
    private static string? Tok(JsonElement obj, string name)
    {
        if (!obj.TryGetProperty(name, out var v)) return null;
        return v.ValueKind switch
        {
            JsonValueKind.String => string.IsNullOrEmpty(v.GetString()) ? null : v.GetString(),
            JsonValueKind.Number => v.TryGetInt32(out int n) ? n.ToString() : null,
            _ => null,
        };
    }
}

using System.Text.Json;
using System.Text.RegularExpressions;

namespace slay_the_spire2_original_card_maker;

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
/// dood.gg のオリジナルカードメーカーが保存したカード 1 枚（API の custom_cards の行）。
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

    /// <summary>
    /// kind ごとの数の欄と範囲。**サイトの src/lib/card-maker-effects.ts と API の EFFECT_SPECS と同じ値**。
    ///
    /// API が検査するようになった（2026-12-21）が、mod が読む cards.json は利用者が手で置けるので
    /// ここでも丸める。表に無い数の欄は落とす（効果は既定値で動く）。
    /// </summary>
    private static readonly Dictionary<string, Dictionary<string, (int Min, int Max)>> Ranges = new()
    {
        ["damage"] = new() { ["n"] = (1, 99), ["t"] = (1, 9) },
        ["block"] = new() { ["n"] = (1, 99) },
        ["draw"] = new() { ["n"] = (1, 9) },
        ["energy"] = new() { ["n"] = (1, 9) },
        ["apply"] = new() { ["n"] = (1, 20) },
        ["gain"] = new() { ["n"] = (1, 20) },
        ["heal"] = new() { ["n"] = (1, 99) },
        ["loseHp"] = new() { ["n"] = (1, 99) },
    };
    /// <summary>記号の欄に許す値（数の欄は Ranges）。表に無い欄名は落とす</summary>
    private static readonly Dictionary<string, HashSet<string>> Tokens = new()
    {
        ["target"] = new() { "enemy", "all" },
        ["power"] = new(StringComparer.Ordinal),   // パワー名は EffectPlan.ResolvePower が見る
    };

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
                    var range = Ranges[kind];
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
                            if (val == null || val.Length > 24) continue;
                            if (range.TryGetValue(prop.Name, out var r))
                            {
                                // 数の欄。`6` でも `"6"` でも、桁あふれでも範囲に丸める（文字列のまま通すと
                                // EffectPlan の int.TryParse が 20 億を読む）
                                if (!int.TryParse(val, System.Globalization.NumberStyles.AllowLeadingSign, System.Globalization.CultureInfo.InvariantCulture, out int num))
                                {
                                    // int に収まらない桁数なら符号だけ見て端へ寄せる（"999…" → 上限、"-999…" → 下限）。
                                    // 数字ですらなければ下限（読めない値を強い側に倒さない）
                                    string t = val.Trim();
                                    bool neg = t.StartsWith('-');
                                    string digits = neg || t.StartsWith('+') ? t[1..] : t;
                                    num = digits.Length > 0 && digits.All(char.IsAsciiDigit) ? (neg ? r.Min : r.Max) : r.Min;
                                }
                                ef.P[prop.Name] = Math.Clamp(num, r.Min, r.Max).ToString(System.Globalization.CultureInfo.InvariantCulture);
                            }
                            else if (Tokens.ContainsKey(prop.Name)) ef.P[prop.Name] = val;
                            // 表に無い欄は落とす（UI にも API にも無い欄なので、効果の意味が変わらない）
                        }
                    }
                    if (e.TryGetProperty("up", out var up) && up.ValueKind == JsonValueKind.Object)
                    {
                        foreach (var prop in up.EnumerateObject())
                        {
                            // 強化できるのは**数の欄だけ**（記号の欄・知らない欄は落とす）。範囲も p と同じ
                            if (!range.TryGetValue(prop.Name, out var r)) continue;
                            if (prop.Value.ValueKind != JsonValueKind.Number || !prop.Value.TryGetInt32(out int n)) continue;
                            ef.Up[prop.Name] = Math.Clamp(n, r.Min, r.Max);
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

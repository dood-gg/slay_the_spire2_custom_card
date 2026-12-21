using System.Text.Json;
using slay_the_spire2_original_card_maker;

int failed = 0;
void Log(bool ok, string name, string extra = "")
{
    Console.WriteLine($"{(ok ? "ok  " : "FAIL")} {name}{(extra.Length > 0 ? "  " + extra : "")}");
    if (!ok) failed++;
}

const string Id = "7222aa06-eeec-4a8c-9a3f-0f1e2d3c4b5a";
CardDef? Parse(string cardJson, out string? why)
{
    string row = $"{{\"id\":\"{Id}\",\"name\":\"試し\",\"locale\":\"ja\",\"card\":{cardJson}}}";
    using var doc = JsonDocument.Parse(row);
    return CardDef.FromJson(doc.RootElement.Clone(), out why);
}
string P(CardDef d, int i, string k) => d.Effects[i].P.TryGetValue(k, out var v) ? v : "(なし)";
string U(CardDef d, int i, string k) => d.Effects[i].Up.TryGetValue(k, out int v) ? v.ToString() : "(なし)";

var baseCard = "\"cardType\":\"ATTACK\",\"cardColor\":\"IRONCLAD\",\"rarity\":\"COMMON\",\"cost\":\"1\",\"text\":\"\"";

// 1. 数字の文字列（API の旧い検査を素通りしていた形）
var d1 = Parse($"{{{baseCard},\"effects\":[{{\"kind\":\"draw\",\"p\":{{\"n\":\"2000000000\"}}}}]}}", out _);
Log(d1 != null && P(d1, 0, "n") == "9", "draw n=\"2000000000\"（文字列）→ 9 に丸まる", d1 == null ? "null" : P(d1, 0, "n"));

var d1b = Parse($"{{{baseCard},\"effects\":[{{\"kind\":\"draw\",\"p\":{{\"n\":\"99999999999999999999\"}}}}]}}", out _);
Log(d1b != null && P(d1b, 0, "n") == "9", "draw n=20 桁（int に収まらない）→ 9", d1b == null ? "null" : P(d1b, 0, "n"));

var d1c = Parse($"{{{baseCard},\"effects\":[{{\"kind\":\"draw\",\"p\":{{\"n\":\"-99999999999\"}}}}]}}", out _);
Log(d1c != null && P(d1c, 0, "n") == "1", "draw n=負の 11 桁 → 1（下限）", d1c == null ? "null" : P(d1c, 0, "n"));

// 2. up（強化後）はどの層でも留まっていなかった
var d2 = Parse($"{{{baseCard},\"effects\":[{{\"kind\":\"damage\",\"p\":{{\"n\":1,\"t\":1}},\"up\":{{\"t\":999}}}}]}}", out _);
Log(d2 != null && U(d2, 0, "t") == "9", "damage up.t=999 → 9", d2 == null ? "null" : U(d2, 0, "t"));

var d3 = Parse($"{{{baseCard},\"effects\":[{{\"kind\":\"block\",\"p\":{{\"n\":1}},\"up\":{{\"n\":-99}}}}]}}", out _);
Log(d3 != null && U(d3, 0, "n") == "1", "block up.n=-99 → 1（下限）", d3 == null ? "null" : U(d3, 0, "n"));

// 3. up に p に無い欄・記号の欄
var d4 = Parse($"{{{baseCard},\"effects\":[{{\"kind\":\"damage\",\"p\":{{\"n\":6,\"t\":1,\"target\":\"enemy\"}},\"up\":{{\"zzz\":5,\"target\":3}}}}]}}", out _);
Log(d4 != null && d4.Effects[0].Up.Count == 0, "up の知らない欄・記号の欄は落ちる", d4 == null ? "null" : string.Join(",", d4.Effects[0].Up.Keys));

// 4. p の知らない欄
var d5 = Parse($"{{{baseCard},\"effects\":[{{\"kind\":\"block\",\"p\":{{\"n\":5,\"zzz\":3,\"qqqqqqqqqqqq\":\"x\"}}}}]}}", out _);
Log(d5 != null && d5.Effects[0].P.Count == 1 && P(d5, 0, "n") == "5", "p の知らない欄は落ちる", d5 == null ? "null" : string.Join(",", d5.Effects[0].P.Keys));

// 5. kind ごとに違う上限（energy 1..9 / apply 1..20 / damage 1..99）
var d6 = Parse($"{{{baseCard},\"effects\":[{{\"kind\":\"energy\",\"p\":{{\"n\":999}}}},{{\"kind\":\"apply\",\"p\":{{\"power\":\"Poison\",\"n\":999,\"target\":\"all\"}}}},{{\"kind\":\"damage\",\"p\":{{\"n\":999,\"t\":99}}}}]}}", out _);
Log(d6 != null && P(d6, 0, "n") == "9" && P(d6, 1, "n") == "20" && P(d6, 2, "n") == "99" && P(d6, 2, "t") == "9",
    "energy→9 / apply→20 / damage n→99 t→9", d6 == null ? "null" : $"{P(d6,0,"n")},{P(d6,1,"n")},{P(d6,2,"n")},{P(d6,2,"t")}");
Log(d6 != null && P(d6, 1, "power") == "Poison" && P(d6, 1, "target") == "all", "記号の欄（power / target）は残る");

// 6. 正しい値はそのまま
var d7 = Parse($"{{{baseCard},\"effects\":[{{\"kind\":\"damage\",\"p\":{{\"n\":6,\"t\":2,\"target\":\"enemy\"}},\"up\":{{\"n\":9}}}}]}}", out _);
Log(d7 != null && P(d7, 0, "n") == "6" && P(d7, 0, "t") == "2" && P(d7, 0, "target") == "enemy" && U(d7, 0, "n") == "9", "範囲の中の値はそのまま");

// 7. 形が違うものは今までどおり落ちる
Parse($"{{\"cardType\":\"NOPE\",\"cardColor\":\"IRONCLAD\",\"rarity\":\"COMMON\",\"text\":\"x\"}}", out string? why7);
Log(why7 == "cardType", "知らない cardType は落ちる", why7 ?? "(null)");

Console.WriteLine(failed == 0 ? "\nall ok" : $"\n{failed} FAILED");
return failed == 0 ? 0 : 1;

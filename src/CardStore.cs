using System.Text;
using System.Text.Json;
using MegaCrit.Sts2.Core.Logging;

namespace slay_the_spire2_original_card_maker;

/// <summary>
/// 取り込むカードの束。
///
/// - 正は API の `GET /custom-cards/pack?game=slay-the-spire-2`（投稿者が mod での配布に同意した公開カードを、色ごとに人気順で上限まで）。
/// - `user://dood_custom_cards/cards.json` にキャッシュ（{"fetched_at":…,"pack":{…},"pinned":[…]}）。
///   型はゲーム起動の最初（mod の初期化）でしか登録できないので、**この起動で使う束はキャッシュから**読む。
///   キャッシュが無いか古ければ、起動を数秒だけ止めて同期で取り直す（それも失敗したら今回はカード無し）。
/// - 背景の取り直し（RefreshInBackground）は次回起動のためのキャッシュ更新と、絵の取得だけ。この起動の札は増えない。
/// - `pinned_ids` の札は束に無くても `GET /custom-cards/:id` で取って足す（公開中で同意があるものだけ API が返す）。
/// - **取り込むのは API が返した札だけ**。手元のファイルから札を足す口は持たない
///   （以前あった `local_cards.json` は 0.2.0 で廃止。置いてあっても読まない）。
/// </summary>
internal static class CardStore
{
    private static List<CardDef> _cards = new();
    public static IReadOnlyList<CardDef> Cards => _cards;
    public static DateTimeOffset? FetchedAt { get; private set; }

    private static string CacheFile => Path.Combine(ModConfig.DataDir, "cards.json");

    public static void LoadAtStartup()
    {
        bool loaded = LoadCache();
        bool stale = !loaded || FetchedAt == null || (DateTimeOffset.UtcNow - FetchedAt.Value).TotalHours > ModConfig.RefreshHours;
        if (ModConfig.Fetch && stale)
        {
            string? body = DoodApi.GetSync(DoodApi.PackUrl, 4, "pack fetch (startup)");
            if (body != null && TryParsePack(body, out var pack))
            {
                var pinned = FetchPinnedSync();
                var cards = Select(pack, pinned);
                _cards = cards;
                FetchedAt = DateTimeOffset.UtcNow;
                SaveCache(body, pinned);
                Log.Info($"[slay_the_spire2_original_card_maker] pack fetched at startup: {cards.Count} cards (pinned {pinned.Count})");
            }
            else if (!loaded)
            {
                Log.Warn("[slay_the_spire2_original_card_maker] no cached pack and the fetch failed; no cards this launch");
            }
        }
        else
        {
            Log.Info($"[slay_the_spire2_original_card_maker] using cached pack: {_cards.Count} cards (fetched {FetchedAt:u})");
        }
    }

    /// <summary>次回起動のためのキャッシュ更新と、いまの札の絵の取得。この起動で使う札は変えない。</summary>
    public static void RefreshInBackground()
    {
        _ = Task.Run(async () =>
        {
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(8)).ConfigureAwait(false);
                if (ModConfig.Fetch)
                {
                    await ArtCache.DownloadMissingAsync(_cards).ConfigureAwait(false);
                    bool stale = FetchedAt == null || (DateTimeOffset.UtcNow - FetchedAt.Value).TotalHours > ModConfig.RefreshHours;
                    if (stale)
                    {
                        string? body = await DoodApi.GetAsync(DoodApi.PackUrl, 30, "pack fetch (background)").ConfigureAwait(false);
                        if (body != null && TryParsePack(body, out var pack))
                        {
                            var pinned = new List<string>();
                            foreach (string id in ModConfig.PinnedIds)
                            {
                                string? one = await DoodApi.GetAsync(DoodApi.CardUrl(id), 15, "pinned card").ConfigureAwait(false);
                                if (one != null) pinned.Add(one);
                            }
                            SaveCache(body, pinned);
                            Log.Info($"[slay_the_spire2_original_card_maker] pack refreshed for next launch: {Select(pack, pinned).Count} cards");
                        }
                    }
                }
            }
            catch (Exception e)
            {
                Log.Warn($"[slay_the_spire2_original_card_maker] background refresh failed: {e.Message}");
            }
        });
    }

    private static List<string> FetchPinnedSync()
    {
        var list = new List<string>();
        foreach (string id in ModConfig.PinnedIds.Take(20))
        {
            string? one = DoodApi.GetSync(DoodApi.CardUrl(id), 3, "pinned card (startup)");
            if (one != null) list.Add(one);
        }
        return list;
    }

    private static bool LoadCache()
    {
        if (!File.Exists(CacheFile)) return false;
        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(CacheFile));
            var root = doc.RootElement;
            if (root.TryGetProperty("fetched_at", out var f) && f.ValueKind == JsonValueKind.String && DateTimeOffset.TryParse(f.GetString(), out var at)) FetchedAt = at;
            if (!root.TryGetProperty("pack", out var pack) || pack.ValueKind != JsonValueKind.Object) return false;
            var pinned = new List<string>();
            if (root.TryGetProperty("pinned", out var pin) && pin.ValueKind == JsonValueKind.Array)
            {
                foreach (var el in pin.EnumerateArray()) pinned.Add(el.GetRawText());
            }
            _cards = Select(pack, pinned);
            return true;
        }
        catch (Exception e)
        {
            Log.Warn($"[slay_the_spire2_original_card_maker] cards.json ignored: {e.Message}");
            return false;
        }
    }

    private static void SaveCache(string packBody, List<string> pinnedBodies)
    {
        try
        {
            var sb = new StringBuilder();
            sb.Append("{\"fetched_at\":").Append(JsonSerializer.Serialize(DateTimeOffset.UtcNow.ToString("o")));
            sb.Append(",\"pack\":").Append(packBody.Trim());
            sb.Append(",\"pinned\":[").Append(string.Join(",", pinnedBodies.Select(b => b.Trim()))).Append("]}");
            // 書く前に JSON として読めることを確かめる（壊れたキャッシュを残さない）
            using (JsonDocument.Parse(sb.ToString())) { }
            File.WriteAllText(CacheFile + ".tmp", sb.ToString(), new UTF8Encoding(false));
            File.Move(CacheFile + ".tmp", CacheFile, overwrite: true);
        }
        catch (Exception e)
        {
            Log.Warn($"[slay_the_spire2_original_card_maker] cards.json could not be written: {e.Message}");
        }
    }

    private static bool TryParsePack(string body, out JsonElement pack)
    {
        pack = default;
        try
        {
            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.ValueKind != JsonValueKind.Object || !doc.RootElement.TryGetProperty("cards", out var cards) || cards.ValueKind != JsonValueKind.Array) return false;
            pack = doc.RootElement.Clone();
            return true;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>束の行を CardDef にし、色ごと・全体の上限で切る（束は API が人気順に並べている）。pinned は上限に関わらず足す。</summary>
    private static List<CardDef> Select(JsonElement pack, List<string> pinnedBodies)
    {
        var result = new List<CardDef>();
        var seen = new HashSet<string>();
        var perColor = new Dictionary<string, int>();
        int skipped = 0;
        if (pack.TryGetProperty("cards", out var rows) && rows.ValueKind == JsonValueKind.Array)
        {
            foreach (var row in rows.EnumerateArray())
            {
                var def = CardDef.FromJson(row, out string? why);
                if (def == null) { skipped++; if (skipped <= 5) Log.Warn($"[slay_the_spire2_original_card_maker] card skipped ({why})"); continue; }
                if (!seen.Add(def.Uid)) continue;
                int n = perColor.GetValueOrDefault(def.CardColor);
                if (n >= ModConfig.PerColor) continue;
                if (result.Count >= ModConfig.MaxCards) break;
                perColor[def.CardColor] = n + 1;
                result.Add(def);
            }
        }
        foreach (string body in pinnedBodies)
        {
            try
            {
                using var doc = JsonDocument.Parse(body);
                var def = CardDef.FromJson(doc.RootElement, out _);
                if (def != null && seen.Add(def.Uid)) result.Add(def);
            }
            catch { /* 壊れた 1 件は飛ばす */ }
        }
        return result;
    }
}

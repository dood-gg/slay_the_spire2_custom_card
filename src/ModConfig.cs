using System.Text;
using System.Text.Json;
using Godot;
using MegaCrit.Sts2.Core.Logging;

namespace slay_the_spire2_original_card_maker;

/// <summary>
/// user://dood_custom_cards/config.json（%APPDATA%\SlayTheSpire2\dood_custom_cards\config.json）。無ければ既定値で作る。
/// {
///   "enabled": false,            // オリジナルカードを報酬プールに混ぜる（メインメニューの「オリジナルカード」で切り替わる。次に始めるランから効く）
///   "consent_accepted": false,   // 初回の同意（投稿者の絵と本文を取り込む・統計の対象外になる）を済ませたか
///   "fetch": true,               // false にすると外部通信を一切しない（カードの束も絵も取らない。手元のキャッシュだけで動く）
///   "api_base": "https://api.dood.gg",
///   "per_color": 12,             // 色（キャラ）ごとに取り込む上限
///   "max_cards": 100,            // 全体の上限
///   "refresh_hours": 6,          // キャッシュをこの時間より古いと起動時に取り直す
///   "pinned_ids": []             // 共有リンクの ?card=<uuid> を並べると、人気順に漏れても必ず取り込む
/// }
/// </summary>
internal static class ModConfig
{
    public static string DataDir { get; private set; } = string.Empty;
    public static bool Enabled { get; set; }
    public static bool ConsentAccepted { get; set; }
    public static bool Fetch { get; private set; } = true;
    public static string ApiBase { get; private set; } = "https://api.dood.gg";
    public static int PerColor { get; private set; } = 12;
    public static int MaxCards { get; private set; } = 100;
    public static int RefreshHours { get; private set; } = 6;
    public static List<string> PinnedIds { get; private set; } = new();

    private static string FilePath => Path.Combine(DataDir, "config.json");

    public static void Load()
    {
        DataDir = Path.Combine(ProjectSettings.GlobalizePath("user://"), "dood_custom_cards");
        Directory.CreateDirectory(DataDir);
        if (!File.Exists(FilePath))
        {
            Save();
            return;
        }
        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(FilePath));
            var root = doc.RootElement;
            Enabled = ReadBool(root, "enabled", Enabled);
            ConsentAccepted = ReadBool(root, "consent_accepted", ConsentAccepted);
            Fetch = ReadBool(root, "fetch", Fetch);
            if (root.TryGetProperty("api_base", out var v) && v.ValueKind == JsonValueKind.String)
            {
                string s = v.GetString()!.TrimEnd('/');
                if (s.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) ApiBase = s;
            }
            PerColor = Math.Clamp(ReadInt(root, "per_color", PerColor), 1, 50);
            MaxCards = Math.Clamp(ReadInt(root, "max_cards", MaxCards), 1, 300);
            RefreshHours = Math.Clamp(ReadInt(root, "refresh_hours", RefreshHours), 1, 24 * 30);
            if (root.TryGetProperty("pinned_ids", out var ids) && ids.ValueKind == JsonValueKind.Array)
            {
                var list = new List<string>();
                foreach (var el in ids.EnumerateArray())
                {
                    if (el.ValueKind != JsonValueKind.String) continue;
                    string? id = el.GetString()?.Trim().ToLowerInvariant();
                    if (id != null && Guid.TryParse(id, out _)) list.Add(id);
                }
                PinnedIds = list;
            }
            Log.Info($"[slay_the_spire2_original_card_maker] config: enabled={Enabled} consent={ConsentAccepted} fetch={Fetch} per_color={PerColor} max_cards={MaxCards} pinned={PinnedIds.Count}");
        }
        catch (Exception e)
        {
            Log.Warn($"[slay_the_spire2_original_card_maker] config.json ignored: {e.Message}");
        }
    }

    public static void Save()
    {
        try
        {
            var obj = new Dictionary<string, object?>
            {
                ["enabled"] = Enabled,
                ["consent_accepted"] = ConsentAccepted,
                ["fetch"] = Fetch,
                ["api_base"] = ApiBase,
                ["per_color"] = PerColor,
                ["max_cards"] = MaxCards,
                ["refresh_hours"] = RefreshHours,
                ["pinned_ids"] = PinnedIds,
            };
            string json = JsonSerializer.Serialize(obj, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(FilePath, json, new UTF8Encoding(false));
        }
        catch (Exception e)
        {
            Log.Warn($"[slay_the_spire2_original_card_maker] config.json could not be written: {e.Message}");
        }
    }

    private static bool ReadBool(JsonElement root, string name, bool fallback)
    {
        if (!root.TryGetProperty(name, out var v)) return fallback;
        return v.ValueKind switch { JsonValueKind.True => true, JsonValueKind.False => false, _ => fallback };
    }

    private static int ReadInt(JsonElement root, string name, int fallback)
    {
        if (!root.TryGetProperty(name, out var v) || v.ValueKind != JsonValueKind.Number) return fallback;
        return v.TryGetInt32(out int i) ? i : fallback;
    }
}

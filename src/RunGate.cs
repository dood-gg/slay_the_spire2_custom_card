using System.Text;
using System.Text.Json;
using HarmonyLib;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Runs;

namespace slay_the_spire2_original_card_maker;

/// <summary>
/// 「このランにオリジナルカードを混ぜるか」の門。
///
/// - 新しいランは、始めた瞬間のメインメニューの設定（ModConfig.Enabled）で決まり、以後そのランでは変わらない。
/// - 続きから再開したランは、始めたときの値を `runs.json`（開始時刻 → true/false）から引く。記録が無い（mod を入れる前に始めた）なら
///   デッキにオリジナルカードがあれば true、無ければ false。
/// - 判定の起点は RunManager.InitializeShared（新規も再開も通る。numReloads == 0 && runTime == 0 なら新規）。
///   SetUpSaved* は async で最初の await の後に InitializeShared へ来るので、そちらに Postfix を当てても開始時刻が取れない。
/// - 結果は `current_run.json` にも書く。slay_the_spire2_pick_assist がランを送るときに読み、オリジナルカード無しのランだけを統計へ送る
///   （この mod は affects_gameplay: true なので、そのままだと pick_assist はすべてのランを改変ありとして送らない）。
/// </summary>
internal static class RunGate
{
    private static bool? _activeForRun;
    private static long _runStartTime;

    private static readonly AccessTools.FieldRef<RunManager, long> StartTimeRef = AccessTools.FieldRefAccess<RunManager, long>("_startTime");
    /// <summary>RunManager.State は公開されていない（getter はある）のでリフレクションで読む</summary>
    private static readonly System.Reflection.MethodInfo? StateGetter = AccessTools.PropertyGetter(typeof(RunManager), "State");

    private static RunState? StateOf(RunManager rm)
    {
        try { return StateGetter?.Invoke(rm, null) as RunState; } catch { return null; }
    }

    private static string RunsFile => Path.Combine(ModConfig.DataDir, "runs.json");
    private static string CurrentRunFile => Path.Combine(ModConfig.DataDir, "current_run.json");

    /// <summary>いま報酬プールにオリジナルカードを混ぜるか。ラン中はそのランの値、メニューではいまの設定。</summary>
    public static bool CustomCardsActive
    {
        get
        {
            try
            {
                RunManager? rm = RunManager.Instance;
                if (rm != null && StateOf(rm) != null && _activeForRun != null && StartTimeRef(rm) == _runStartTime) return _activeForRun.Value;
            }
            catch { /* ランの外 */ }
            return ModConfig.Enabled;
        }
    }

    public static void OnRunInitialized(RunManager rm, long startTime, long runTime, int numReloads)
    {
        try
        {
            bool isNew = numReloads == 0 && runTime == 0;
            bool active;
            if (isNew)
            {
                active = ModConfig.Enabled;
            }
            else
            {
                bool? recorded = Lookup(startTime);
                active = recorded ?? DeckHasCustomCards(rm);
                if (recorded == null) Log.Info($"[slay_the_spire2_original_card_maker] resumed run {startTime} had no record; deck scan → custom_cards={active}");
            }
            _activeForRun = active;
            _runStartTime = startTime;
            Save(startTime, active);
            WriteCurrent(startTime, active);
            Log.Info($"[slay_the_spire2_original_card_maker] run {startTime} {(isNew ? "started" : "resumed")}: custom_cards={active}");
        }
        catch (Exception e)
        {
            Log.Warn($"[slay_the_spire2_original_card_maker] run gate failed: {e.Message}");
        }
    }

    private static bool DeckHasCustomCards(RunManager rm)
    {
        try
        {
            var state = StateOf(rm);
            if (state == null) return false;
            foreach (var player in state.Players)
            {
                foreach (var card in player.Deck.Cards)
                {
                    if (card is DoodCardBase) return true;
                }
            }
        }
        catch { /* 形が違っても落とさない */ }
        return false;
    }

    private static Dictionary<string, bool> ReadRuns()
    {
        try
        {
            if (!File.Exists(RunsFile)) return new();
            using var doc = JsonDocument.Parse(File.ReadAllText(RunsFile));
            var dict = new Dictionary<string, bool>();
            foreach (var p in doc.RootElement.EnumerateObject())
            {
                if (p.Value.ValueKind is JsonValueKind.True or JsonValueKind.False) dict[p.Name] = p.Value.GetBoolean();
            }
            return dict;
        }
        catch
        {
            return new();
        }
    }

    private static bool? Lookup(long startTime) => ReadRuns().TryGetValue(startTime.ToString(), out bool v) ? v : null;

    private static void Save(long startTime, bool active)
    {
        try
        {
            var dict = ReadRuns();
            dict[startTime.ToString()] = active;
            // 古い記録は 200 件で切る（開始時刻の昇順）
            if (dict.Count > 200)
            {
                foreach (var k in dict.Keys.OrderBy(k => long.TryParse(k, out long t) ? t : 0).Take(dict.Count - 200).ToList()) dict.Remove(k);
            }
            File.WriteAllText(RunsFile, JsonSerializer.Serialize(dict), new UTF8Encoding(false));
        }
        catch (Exception e)
        {
            Log.Warn($"[slay_the_spire2_original_card_maker] runs.json could not be written: {e.Message}");
        }
    }

    private static void WriteCurrent(long startTime, bool active)
    {
        try
        {
            var obj = new Dictionary<string, object?>
            {
                ["mod"] = ModEntry.ModId,
                ["version"] = ModEntry.Version,
                ["start_time"] = startTime,
                ["custom_cards"] = active,
                ["cards_loaded"] = CardRegistry.Count,
                ["written_at"] = DateTimeOffset.UtcNow.ToString("o"),
            };
            File.WriteAllText(CurrentRunFile, JsonSerializer.Serialize(obj), new UTF8Encoding(false));
        }
        catch (Exception e)
        {
            Log.Warn($"[slay_the_spire2_original_card_maker] current_run.json could not be written: {e.Message}");
        }
    }
}

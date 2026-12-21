using Godot;
using MegaCrit.Sts2.Core.Logging;

namespace slay_the_spire2_original_card_maker;

/// <summary>
/// 券面の絵。dood.gg にアップロードされた画像（WebP / PNG / JPEG。枠に合わせて 500×380 に切ってある）を
/// `user://dood_custom_cards/art/&lt;uid&gt;.img` に落とし、初めて要るときにメインスレッドで Texture2D にする。
/// 小（Portrait: ゲームのアトラスの券面絵と同じ 250×190）と大（BigPortrait: 検分画面）の 2 枚を持つ。
/// 絵が無い・まだ落ちていないカードは、ゲームの「絵なし」用のアトラス絵のまま（CardModel.MissingPortraitPath）。
/// </summary>
internal static class ArtCache
{
    private static readonly Dictionary<string, Texture2D?> Small = new();
    private static readonly Dictionary<string, Texture2D?> Big = new();

    private static string Dir => Path.Combine(ModConfig.DataDir, "art");
    public static string FileFor(string uid) => Path.Combine(Dir, uid + ".img");

    /// <summary>メインスレッドから呼ぶ（Texture2D を作る）。無ければ false。</summary>
    public static bool TryGet(CardDef def, bool big, out Texture2D texture)
    {
        texture = null!;
        var dict = big ? Big : Small;
        lock (dict)
        {
            if (dict.TryGetValue(def.Uid, out var cached))
            {
                if (cached == null) return false;
                texture = cached;
                return true;
            }
        }
        string file = FileFor(def.Uid);
        if (!File.Exists(file)) return false;
        try
        {
            byte[] bytes = File.ReadAllBytes(file);
            var img = new Image();
            Error err = LoadImage(img, bytes);
            if (err != Error.Ok || img.IsEmpty())
            {
                Log.Warn($"[slay_the_spire2_original_card_maker] art for {def.Uid} could not be decoded ({err})");
                lock (dict) dict[def.Uid] = null;
                return false;
            }
            if (!big)
            {
                if (img.GetWidth() != 250 || img.GetHeight() != 190) img.Resize(250, 190, Image.Interpolation.Lanczos);
            }
            else if (img.GetWidth() > 1000)
            {
                img.Resize(1000, Math.Max(1, (int)Math.Round(1000.0 * img.GetHeight() / img.GetWidth())), Image.Interpolation.Lanczos);
            }
            var tex = ImageTexture.CreateFromImage(img);
            lock (dict) dict[def.Uid] = tex;
            texture = tex;
            return true;
        }
        catch (Exception e)
        {
            Log.Warn($"[slay_the_spire2_original_card_maker] art for {def.Uid} failed: {e.Message}");
            lock (dict) dict[def.Uid] = null;
            return false;
        }
    }

    private static Error LoadImage(Image img, byte[] b)
    {
        if (b.Length >= 12 && b[0] == (byte)'R' && b[1] == (byte)'I' && b[2] == (byte)'F' && b[3] == (byte)'F' && b[8] == (byte)'W' && b[9] == (byte)'E' && b[10] == (byte)'B' && b[11] == (byte)'P')
            return img.LoadWebpFromBuffer(b);
        if (b.Length >= 8 && b[0] == 0x89 && b[1] == (byte)'P' && b[2] == (byte)'N' && b[3] == (byte)'G')
            return img.LoadPngFromBuffer(b);
        if (b.Length >= 3 && b[0] == 0xFF && b[1] == 0xD8)
            return img.LoadJpgFromBuffer(b);
        return Error.FileUnrecognized;
    }

    /// <summary>手元に無い絵を順に落とす（背景スレッド）。失敗した札は次回また試す。</summary>
    public static async Task DownloadMissingAsync(IReadOnlyList<CardDef> cards)
    {
        Directory.CreateDirectory(Dir);
        int got = 0;
        foreach (var d in cards)
        {
            if (string.IsNullOrEmpty(d.ArtUrl)) continue;
            string file = FileFor(d.Uid);
            if (File.Exists(file)) continue;
            try
            {
                byte[]? bytes = await DoodApi.DownloadAsync(d.ArtUrl!).ConfigureAwait(false);
                if (bytes == null || bytes.Length == 0) continue;
                await File.WriteAllBytesAsync(file + ".tmp", bytes).ConfigureAwait(false);
                File.Move(file + ".tmp", file, overwrite: true);
                got++;
            }
            catch (Exception e)
            {
                Log.Warn($"[slay_the_spire2_original_card_maker] art download failed for {d.Uid}: {e.Message}");
            }
        }
        if (got > 0) Log.Info($"[slay_the_spire2_original_card_maker] downloaded art for {got} cards");
    }
}

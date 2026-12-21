using MegaCrit.Sts2.Core.Logging;

namespace slay_the_spire2_original_card_maker;

/// <summary>
/// dood.gg の API との通信。
/// - `HttpClient` は Godot.HttpClient と名前が衝突するので System.Net.Http を完全修飾。
/// - api.dood.gg は短い User-Agent を受け付けないことがあるので、ブラウザ風の UA に mod 名と版を添える（slay_the_spire2_pick_assist と同じ）。
/// - 絵は POST /media が置いた `https://…/uploads/images/…` だけ落とす（API も同じ規則で受け付けている）。
/// - 起動時の同期取得は Task.Run の中で await し、メインスレッド（Godot の同期コンテキスト）で待つだけにする。
/// </summary>
internal static class DoodApi
{
    public static string PackUrl =>
        $"{ModConfig.ApiBase}/custom-cards/pack?game=slay-the-spire-2&per_color={ModConfig.PerColor}&limit={ModConfig.MaxCards}";

    /// <summary>pinned_ids の 1 件。`?mod=1` を付けると API が「mod で配ってよい」に同意した札だけ返す（2026-12-21）。</summary>
    public static string CardUrl(string id) => $"{ModConfig.ApiBase}/custom-cards/{Uri.EscapeDataString(id)}?mod=1";

    private static System.Net.Http.HttpClient Create(int timeoutSeconds)
    {
        var handler = new System.Net.Http.HttpClientHandler { AutomaticDecompression = System.Net.DecompressionMethods.All };
        var http = new System.Net.Http.HttpClient(handler) { Timeout = TimeSpan.FromSeconds(timeoutSeconds) };
        http.DefaultRequestHeaders.TryAddWithoutValidation(
            "User-Agent",
            $"Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) slay_the_spire2_original_card_maker/{ModEntry.Version} Chrome/130.0 Safari/537.36");
        http.DefaultRequestHeaders.TryAddWithoutValidation("Accept", "application/json");
        return http;
    }

    /// <summary>起動時に使う短い同期取得。失敗は null（ログだけ）。</summary>
    public static string? GetSync(string url, int timeoutSeconds, string what)
    {
        try
        {
            return Task.Run(() => GetAsync(url, timeoutSeconds, what)).GetAwaiter().GetResult();
        }
        catch (Exception e)
        {
            Log.Warn($"[slay_the_spire2_original_card_maker] {what} failed: {e.Message}");
            return null;
        }
    }

    public static async Task<string?> GetAsync(string url, int timeoutSeconds, string what)
    {
        using var http = Create(timeoutSeconds);
        using var res = await http.GetAsync(url).ConfigureAwait(false);
        if (!res.IsSuccessStatusCode)
        {
            Log.Warn($"[slay_the_spire2_original_card_maker] {what} HTTP {(int)res.StatusCode}");
            return null;
        }
        return await res.Content.ReadAsStringAsync().ConfigureAwait(false);
    }

    /// <summary>
    /// 絵として落としてよい URL。サイトの `POST /media` が置いた
    /// `https://…/uploads/images/&lt;sha256 32 桁&gt;.&lt;ext&gt;` だけ（API の cleanArtUrl と同じ形）。
    /// 旧 presigned 経路のキー（`&lt;時刻&gt;_&lt;uid&gt;_&lt;名前&gt;`）は**バイト列がサイトの API を通らず寸法を見ていない**ので外す。
    /// 手で置いた cards.json からそちらを指して、数 KB の巨大画像を復号させられるのを防ぐ。
    /// </summary>
    private static readonly System.Text.RegularExpressions.Regex ArtPathRe =
        new(@"/uploads/images/[0-9a-f]{32}\.(?:png|jpg|gif|webp|avif)$", System.Text.RegularExpressions.RegexOptions.Compiled);

    public static bool IsAllowedArtUrl(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var u)) return false;
        if (!string.Equals(u.Scheme, "https", StringComparison.OrdinalIgnoreCase)) return false;
        return ArtPathRe.IsMatch(u.AbsolutePath);
    }

    /// <summary>絵を落とす（12MB まで）。許可されない URL・失敗は null。</summary>
    public static async Task<byte[]?> DownloadAsync(string url, int maxBytes = 12_000_000)
    {
        if (!IsAllowedArtUrl(url)) return null;
        using var http = Create(30);
        using var res = await http.GetAsync(url, System.Net.Http.HttpCompletionOption.ResponseHeadersRead).ConfigureAwait(false);
        if (!res.IsSuccessStatusCode) return null;
        if (res.Content.Headers.ContentLength is long len && len > maxBytes) return null;
        byte[] bytes = await res.Content.ReadAsByteArrayAsync().ConfigureAwait(false);
        return bytes.Length > maxBytes ? null : bytes;
    }
}

namespace slay_the_spire2_original_card_maker;
/// <summary>本物は HTTP を持つので、形の検査だけ写した差し替え（CardDef.FromJson が呼ぶのはこれだけ）。</summary>
internal static class DoodApi
{
    public static bool IsAllowedArtUrl(string url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var u)
        && string.Equals(u.Scheme, "https", StringComparison.OrdinalIgnoreCase)
        && u.AbsolutePath.Contains("/uploads/images/", StringComparison.Ordinal);
}

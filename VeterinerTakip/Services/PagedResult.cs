namespace VeterinerTakip.Services;

// Sayfalanmış liste sonucu (yönetim listeleri): bir sayfanın kayıtları, toplam kayıt sayısı ve etkin sıralama.
// Sort / Descending, istekten gelen değer geçersizse servisin kullandığı varsayılanı gösterir (başlıklardaki ok için).
public record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount, string Sort, bool Descending)
{
    public const int DefaultPageSize = 20;

    public int TotalPages => Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));
    public bool HasPrevious => Page > 1;
    public bool HasNext => Page < TotalPages;
    // "21-40 / 53" gösterimi için; kayıt yoksa 0
    public int FirstItem => TotalCount == 0 ? 0 : (Page - 1) * PageSize + 1;
    public int LastItem => TotalCount == 0 ? 0 : FirstItem + Items.Count - 1;
}

// Sayfa / sıralama parametrelerinin ortak, güvenli çözümü (ham metin hiçbir zaman sorguya girmez)
public static class ListPaging
{
    // Geçersiz (< 1) sayfa 1 olur; toplam sayfayı aşan sayfa son sayfaya çekilir (ör. son kayıt silindikten sonra)
    public static int ClampPage(int? page, int totalCount, int pageSize)
    {
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
        return Math.Clamp(page ?? 1, 1, totalPages);
    }

    // Beyaz liste dışındaki anahtar varsayılana düşer
    public static string ResolveSort(string? sort, IReadOnlyCollection<string> allowed, string defaultSort) =>
        sort != null && allowed.Contains(sort, StringComparer.OrdinalIgnoreCase)
            ? allowed.First(k => string.Equals(k, sort, StringComparison.OrdinalIgnoreCase))
            : defaultSort;

    // "asc" / "desc" dışındaki değer, o sıralamanın varsayılan yönüne düşer
    public static bool ResolveDescending(string? dir, bool defaultDescending) =>
        string.Equals(dir, "desc", StringComparison.OrdinalIgnoreCase) ? true
        : string.Equals(dir, "asc", StringComparison.OrdinalIgnoreCase) ? false
        : defaultDescending;
}

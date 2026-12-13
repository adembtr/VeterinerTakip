namespace VeterinerTakip.Helpers;

// Sayfa başlığındaki (_PageHeader) içerik yolu adımı. Url boşsa adım bağlantısız gösterilir.
public record Crumb(string Text, string? Url = null);

// Boş liste durumu (_EmptyState): ikon, başlık, açıklama ve isteğe bağlı eylem düğmesi
public record EmptyState(string Icon, string Title, string? Text = null, string? ActionText = null, string? ActionUrl = null);

// Bölümlü formlarda bölüm başlığı (_FormSectionHead): ikon, başlık, kısa açıklama
public record FormSection(string Icon, string Title, string? Text = null);

// Sıralanabilir tablo başlığı (_SortHeader). Route: korunacak filtreler (sort / dir / page hariç).
public record SortHeader(string Label, string Key, string CurrentSort, bool CurrentDescending, bool DefaultDescending,
    IDictionary<string, string?> Route, string? CssClass = null);

// Sayfa gezgini (_Pager). Route: korunacak filtreler ve sıralama (page hariç).
public record PagerModel(int Page, int TotalPages, int First, int Last, int Total, IDictionary<string, string?> Route);

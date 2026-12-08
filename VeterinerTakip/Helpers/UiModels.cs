namespace VeterinerTakip.Helpers;

// Sayfa başlığındaki (_PageHeader) içerik yolu adımı. Url boşsa adım bağlantısız gösterilir.
public record Crumb(string Text, string? Url = null);

// Boş liste durumu (_EmptyState): ikon, başlık, açıklama ve isteğe bağlı eylem düğmesi
public record EmptyState(string Icon, string Title, string? Text = null, string? ActionText = null, string? ActionUrl = null);

// Bölümlü formlarda bölüm başlığı (_FormSectionHead): ikon, başlık, kısa açıklama
public record FormSection(string Icon, string Title, string? Text = null);

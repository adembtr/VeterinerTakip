using System.Globalization;
using System.Text;

namespace VeterinerTakip.Services;

// Yönetim raporlarını Türkçe Excel'in doğrudan açabileceği CSV dosyasına çevirir:
// UTF-8 + BOM (Türkçe karakterler bozulmasın), ';' ayraç, ondalık virgül (1234,50), RFC 4180 tırnaklama.
// Veriyi kendisi sorgulamaz; IReportService'in döndürdüğü satırları biçimlendirir (LINQ sorguları tek yerde kalır).
public static class ReportCsvWriter
{
    public const char Separator = ';';
    public const string ContentType = "text/csv; charset=utf-8";

    private static readonly UTF8Encoding Utf8WithBom = new(encoderShouldEmitUTF8Identifier: true);

    // Hizmetlere göre aylık özet: hizmet satırları + (kayıt varsa) en altta toplam satırı
    public static byte[] ServiceReport(MonthlyServiceSummary summary)
    {
        var csv = new StringBuilder();
        AppendRow(csv, "Hizmet", "Klinik", "Randevu Sayısı", "Tamamlanan", "İptal / Red", "Ciro (TL)");
        foreach (var r in summary.Rows)
            AppendRow(csv, r.ServiceName, r.ClinicName, Number(r.AppointmentCount), Number(r.CompletedCount),
                Number(r.CancelledOrRejectedCount), Money(r.Revenue));
        if (summary.Rows.Count > 0)
            AppendRow(csv, "Toplam", "", Number(summary.TotalAppointments), Number(summary.TotalCompleted),
                Number(summary.TotalCancelledOrRejected), Money(summary.TotalRevenue));
        return ToBytes(csv);
    }

    // Hekimlere göre rapor: hekim satırları + (kayıt varsa) en altta toplam satırı
    public static byte[] VeterinarianReport(IReadOnlyList<VeterinarianReportRow> rows)
    {
        var csv = new StringBuilder();
        AppendRow(csv, "Veteriner Hekim", "Klinik", "Randevu Sayısı", "Tamamlanan", "Bekleyen", "İptal / Red", "Ciro (TL)");
        foreach (var r in rows)
            AppendRow(csv, r.VeterinarianName, r.ClinicName, Number(r.AppointmentCount), Number(r.CompletedCount),
                Number(r.PendingCount), Number(r.CancelledOrRejectedCount), Money(r.Revenue));
        if (rows.Count > 0)
            AppendRow(csv, "Toplam", "", Number(rows.Sum(r => r.AppointmentCount)), Number(rows.Sum(r => r.CompletedCount)),
                Number(rows.Sum(r => r.PendingCount)), Number(rows.Sum(r => r.CancelledOrRejectedCount)),
                Money(rows.Sum(r => r.Revenue)));
        return ToBytes(csv);
    }

    // Örn. hizmet-raporu-2026-12.csv (ay her zaman yyyy-MM, sunucunun dil ayarından bağımsız)
    public static string FileName(string prefix, DateOnly monthStart) =>
        $"{prefix}-{monthStart.ToString("yyyy-MM", CultureInfo.InvariantCulture)}.csv";

    // Türkçe Excel ondalık ayracı virgüldür; binlik ayraç kullanılmaz: 1234,50
    public static string Money(decimal value) =>
        value.ToString("0.00", CultureInfo.InvariantCulture).Replace('.', ',');

    // Hücre değerini CSV'ye uygun hale getirir:
    // - '=', '+', '-', '@' ile başlayan metin Excel'de formül gibi çalışmasın diye başına ' eklenir (CSV enjeksiyonu)
    // - ';', '"' veya satır sonu içeren değer çift tırnak içine alınır, içindeki " iki kez yazılır
    public static string Escape(string? value)
    {
        var text = value ?? "";
        if (text.Length > 0 && "=+-@".Contains(text[0]))
            text = "'" + text;
        return text.IndexOfAny([Separator, '"', '\r', '\n']) >= 0
            ? "\"" + text.Replace("\"", "\"\"") + "\""
            : text;
    }

    private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);

    // Sayı hücreleri (Number/Money) negatif olmadığı için Escape onları değiştirmez
    private static void AppendRow(StringBuilder csv, params string?[] cells) =>
        csv.Append(string.Join(Separator, cells.Select(Escape))).Append("\r\n");

    private static byte[] ToBytes(StringBuilder csv) =>
        [.. Utf8WithBom.GetPreamble(), .. Utf8WithBom.GetBytes(csv.ToString())];
}

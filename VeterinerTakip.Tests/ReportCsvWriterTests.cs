using System.Text;
using VeterinerTakip.Models;
using VeterinerTakip.Services;

namespace VeterinerTakip.Tests;

// Yönetim panelindeki "Hizmet CSV" / "Hekim CSV" indirmelerinin kullandığı ReportCsvWriter testleri:
// UTF-8 BOM, başlık satırı, ';' ayraç, tırnaklama, ondalık virgül, toplam satırı, boş rapor ve ay filtresi.
public sealed class ReportCsvWriterTests : IDisposable
{
    private const string ServiceHeader = "Hizmet;Klinik;Randevu Sayısı;Tamamlanan;İptal / Red;Ciro (TL)";
    private const string VetHeader = "Veteriner Hekim;Klinik;Randevu Sayısı;Tamamlanan;Bekleyen;İptal / Red;Ciro (TL)";
    private static readonly DateOnly Today = new(2026, 12, 15);
    private static readonly DateOnly December = new(2026, 12, 1);

    private readonly BookingTestDb _db = new();

    public void Dispose() => _db.Dispose();

    // BOM'u doğrular, kalan metni satırlara ayırır (her satır CRLF ile biter)
    private static string[] Lines(byte[] csv)
    {
        Assert.True(csv.Length >= 3, "CSV boş olmamalı");
        Assert.Equal(new byte[] { 0xEF, 0xBB, 0xBF }, csv[..3]);
        var text = Encoding.UTF8.GetString(csv, 3, csv.Length - 3);
        Assert.EndsWith("\r\n", text);
        return text[..^2].Split("\r\n");
    }

    private static MonthlyServiceSummary Summary(params ServiceReportRow[] rows) =>
        new(December, new DateOnly(2026, 12, 31), rows.Sum(r => r.AppointmentCount), rows.Sum(r => r.CompletedCount),
            rows.Sum(r => r.CancelledOrRejectedCount), rows.Sum(r => r.Revenue), rows.ToList());

    // ================= Hizmet raporu =================

    [Fact]
    public void ServiceReport_EmptyMonth_OnlyBomAndHeader()
    {
        var lines = Lines(ReportCsvWriter.ServiceReport(Summary()));
        Assert.Equal(new[] { ServiceHeader }, lines);
    }

    [Fact]
    public void ServiceReport_RowsThenTotal_WithTurkishCharactersAndDecimalComma()
    {
        var csv = ReportCsvWriter.ServiceReport(Summary(
            new ServiceReportRow(1, "Kısırlaştırma", "Serdivan Dostlar Veteriner Kliniği", 3, 2, 1, 3000.5m),
            new ServiceReportRow(2, "Kuduz Aşısı", "Sapanca Göl Hayvan Hastanesi", 4, 4, 0, 1234m)));

        var lines = Lines(csv);
        Assert.Equal(4, lines.Length);
        Assert.Equal(ServiceHeader, lines[0]);
        Assert.Equal("Kısırlaştırma;Serdivan Dostlar Veteriner Kliniği;3;2;1;3000,50", lines[1]);
        Assert.Equal("Kuduz Aşısı;Sapanca Göl Hayvan Hastanesi;4;4;0;1234,00", lines[2]);
        Assert.Equal("Toplam;;7;6;1;4234,50", lines[3]);
    }

    [Fact]
    public void ServiceReport_NameWithSeparatorOrQuote_IsQuoted()
    {
        var lines = Lines(ReportCsvWriter.ServiceReport(Summary(
            new ServiceReportRow(1, "Tıraş; bakım \"lüks\"", "Test Kliniği", 1, 1, 0, 450m))));
        Assert.Equal("\"Tıraş; bakım \"\"lüks\"\"\";Test Kliniği;1;1;0;450,00", lines[1]);
    }

    // ================= Hekim raporu =================

    [Fact]
    public void VeterinarianReport_Empty_OnlyHeader()
    {
        Assert.Equal(new[] { VetHeader }, Lines(ReportCsvWriter.VeterinarianReport([])));
    }

    [Fact]
    public void VeterinarianReport_RowsThenTotal()
    {
        var lines = Lines(ReportCsvWriter.VeterinarianReport(
        [
            new VeterinarianReportRow(1, "Uzm. Vet. Hek. Selin Karataş", "Serdivan Dostlar Veteriner Kliniği", 5, 3, 1, 1, 1500m),
            new VeterinarianReportRow(2, "Vet. Hek. Kerem Aydoğan", "Serdivan Dostlar Veteriner Kliniği", 2, 0, 2, 0, 0m)
        ]));
        Assert.Equal(4, lines.Length);
        Assert.Equal(VetHeader, lines[0]);
        Assert.Equal("Uzm. Vet. Hek. Selin Karataş;Serdivan Dostlar Veteriner Kliniği;5;3;1;1;1500,00", lines[1]);
        Assert.Equal("Vet. Hek. Kerem Aydoğan;Serdivan Dostlar Veteriner Kliniği;2;0;2;0;0,00", lines[2]);
        Assert.Equal("Toplam;;7;3;3;1;1500,00", lines[3]);
    }

    // ================= Hücre biçimleri =================

    [Theory]
    [InlineData("Kuduz Aşısı", "Kuduz Aşısı")]
    [InlineData("", "")]
    [InlineData(null, "")]
    [InlineData("a;b", "\"a;b\"")]
    [InlineData("12\" ekran", "\"12\"\" ekran\"")]
    [InlineData("satır\nalt satır", "\"satır\nalt satır\"")]
    [InlineData("satır\r\nalt", "\"satır\r\nalt\"")]
    [InlineData("=1+1", "'=1+1")]
    [InlineData("+90 555", "'+90 555")]
    [InlineData("-bakım", "'-bakım")]
    [InlineData("@ref", "'@ref")]
    [InlineData("=A1;B1", "\"'=A1;B1\"")]
    public void Escape_QuotesAndGuardsFormulaCells(string? input, string expected)
    {
        Assert.Equal(expected, ReportCsvWriter.Escape(input));
    }

    [Theory]
    [InlineData("0", "0,00")]
    [InlineData("450", "450,00")]
    [InlineData("1234.5", "1234,50")]
    [InlineData("1000000", "1000000,00")]
    [InlineData("99.99", "99,99")]
    public void Money_UsesDecimalCommaWithoutThousandsSeparator(string value, string expected)
    {
        Assert.Equal(expected, ReportCsvWriter.Money(decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture)));
    }

    [Theory]
    [InlineData("hizmet-raporu", 2026, 12, "hizmet-raporu-2026-12.csv")]
    [InlineData("hekim-raporu", 2027, 1, "hekim-raporu-2027-01.csv")]
    public void FileName_UsesYearAndMonth(string prefix, int year, int month, string expected)
    {
        Assert.Equal(expected, ReportCsvWriter.FileName(prefix, new DateOnly(year, month, 1)));
    }

    // ================= Gerçek servis verisiyle ay filtresi =================

    [Fact]
    public async Task ServiceReport_FromService_OnlySelectedMonth()
    {
        _db.AddExistingAppointment(new DateTime(2026, 12, 10, 10, 0, 0), AppointmentStatus.Tamamlandi, price: 500m);
        _db.AddExistingAppointment(new DateTime(2026, 12, 11, 11, 0, 0), AppointmentStatus.Bekliyor, price: 500m);
        _db.AddExistingAppointment(new DateTime(2026, 11, 20, 10, 0, 0), AppointmentStatus.Tamamlandi, price: 900m);

        var summary = await _db.NewReportService().ByServiceForMonthAsync("2026-12", Today);
        var lines = Lines(ReportCsvWriter.ServiceReport(summary));

        Assert.Equal(3, lines.Length); // başlık + 1 hizmet + toplam (Kasım randevusu dahil değil)
        var cells = lines[1].Split(';');
        Assert.Equal("Test Kliniği", cells[1]);
        Assert.Equal(new[] { "2", "1", "0", "500,00" }, cells[2..]);
        Assert.Equal("Toplam;;2;1;0;500,00", lines[2]);
    }

    [Fact]
    public async Task VeterinarianReport_FromService_OnlySelectedMonth()
    {
        _db.AddExistingAppointment(new DateTime(2026, 12, 1, 9, 0, 0), AppointmentStatus.Tamamlandi, price: 700m);
        _db.AddExistingAppointment(new DateTime(2026, 12, 31, 16, 30, 0), AppointmentStatus.Iptal, price: 700m);
        _db.AddExistingAppointment(new DateTime(2027, 1, 1, 9, 0, 0), AppointmentStatus.Tamamlandi, price: 700m);

        var rows = await _db.NewReportService().ByVeterinarianAsync(December, December.AddMonths(1).AddDays(-1));
        var lines = Lines(ReportCsvWriter.VeterinarianReport(rows));

        Assert.Equal(3, lines.Length); // başlık + 1 hekim + toplam (Ocak randevusu dahil değil)
        Assert.Equal(new[] { "2", "1", "0", "1", "700,00" }, lines[1].Split(';')[2..]);
        Assert.Equal("Toplam;;2;1;0;1;700,00", lines[2]);
    }
}

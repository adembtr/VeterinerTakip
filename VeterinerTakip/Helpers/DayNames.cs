namespace VeterinerTakip.Helpers;

// Gün adlarını sunucunun dil ayarından bağımsız olarak Türkçe verir; haftayı Pazartesi'den başlatır.
public static class DayNames
{
    public static readonly DayOfWeek[] WeekOrder =
    {
        DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
        DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday
    };

    public static string Turkish(DayOfWeek day) => day switch
    {
        DayOfWeek.Monday => "Pazartesi",
        DayOfWeek.Tuesday => "Salı",
        DayOfWeek.Wednesday => "Çarşamba",
        DayOfWeek.Thursday => "Perşembe",
        DayOfWeek.Friday => "Cuma",
        DayOfWeek.Saturday => "Cumartesi",
        _ => "Pazar"
    };

    // Sıralama anahtarı: Pazartesi = 0 ... Pazar = 6
    public static int SortKey(DayOfWeek day) => ((int)day + 6) % 7;
}

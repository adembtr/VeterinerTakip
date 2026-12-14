using VeterinerTakip.Models;
using VeterinerTakip.Services;

namespace VeterinerTakip.Helpers;

// Haftalık takvimin satır / blok yerleşimi (sadece hesap; sorgu AppointmentService.GetVetWeekAsync'te).
// Zaman ekseni 15 dakikalık dilimlerdir. Hiçbir randevunun kapsamadığı ardışık boş dilimler (Compact eşiği ve üstü)
// tek bir dar "boşluk" satırına sıkıştırılır; her randevu, süresi kadar dilimi kaplayan tek blok olarak çizilir.
public record CalendarRow(int StartSlot, int SlotCount, bool IsGap, TimeOnly Start, TimeOnly End);

// Row / RowSpan: ızgara satırı (1'den; 1. satır gün başlıklarıdır, bu yüzden değerler zaten +1'lidir)
public record CalendarBlock(Appointment Appointment, int DayIndex, int Row, int RowSpan);

public class WeekCalendar
{
    public DateOnly WeekStart { get; init; }
    public IReadOnlyList<DateOnly> Days { get; init; } = Array.Empty<DateOnly>();
    public IReadOnlyList<CalendarRow> Rows { get; init; } = Array.Empty<CalendarRow>();
    public IReadOnlyList<CalendarBlock> Blocks { get; init; } = Array.Empty<CalendarBlock>();
    // [gün, satır] -> o gün o satırda klinik açık mı
    public bool[,] Open { get; init; } = new bool[7, 0];
    public TimeOnly RangeStart { get; init; }
    public TimeOnly RangeEnd { get; init; }
}

public static class WeekCalendarLayout
{
    public const int SlotMinutes = 15;
    // Bu kadar veya daha fazla ardışık boş dilim tek satıra sıkıştırılır (varsayılan 3 dilim = 45 dakika)
    public const int CompactFrom = 3;

    public static WeekCalendar Build(VetWeek week)
    {
        var days = Enumerable.Range(0, 7).Select(i => week.WeekStart.AddDays(i)).ToList();
        var hoursByDay = week.ClinicHours.GroupBy(h => h.DayOfWeek).ToDictionary(g => g.Key, g => g.First());

        // Görünen aralık: açık günlerin en erken açılışı / en geç kapanışı ile randevuların taştığı saatler (15 dakikaya yuvarlı)
        var starts = new List<int>();
        var ends = new List<int>();
        foreach (var d in days)
            if (hoursByDay.TryGetValue(d.DayOfWeek, out var h) && h.IsOpen)
            {
                starts.Add(Minutes(h.OpenTime));
                ends.Add(Minutes(h.CloseTime));
            }
        foreach (var a in week.Appointments)
        {
            starts.Add(Minutes(TimeOnly.FromDateTime(a.StartTime)));
            ends.Add(a.EndTime.Date > a.StartTime.Date || a.EndTime.TimeOfDay == TimeSpan.Zero ? 24 * 60 : Minutes(TimeOnly.FromDateTime(a.EndTime)));
        }
        if (starts.Count == 0)
        {
            starts.Add(9 * 60);
            ends.Add(18 * 60);
        }
        var rangeStart = starts.Min() / SlotMinutes * SlotMinutes;
        var rangeEnd = (int)Math.Ceiling(ends.Max() / (double)SlotMinutes) * SlotMinutes;
        if (rangeEnd <= rangeStart)
            rangeEnd = rangeStart + SlotMinutes;
        var slotCount = (rangeEnd - rangeStart) / SlotMinutes;

        // Hangi dilimleri en az bir randevu kaplıyor
        var used = new bool[slotCount];
        var spans = new List<(Appointment A, int Day, int First, int Last)>();
        foreach (var a in week.Appointments)
        {
            var day = days.IndexOf(DateOnly.FromDateTime(a.StartTime));
            if (day < 0)
                continue;
            var first = (Minutes(TimeOnly.FromDateTime(a.StartTime)) - rangeStart) / SlotMinutes;
            var endMin = Minutes(TimeOnly.FromDateTime(a.EndTime));
            if (endMin == 0 || a.EndTime.Date > a.StartTime.Date)
                endMin = 24 * 60;
            var last = (int)Math.Ceiling((endMin - rangeStart) / (double)SlotMinutes) - 1;
            first = Math.Clamp(first, 0, slotCount - 1);
            last = Math.Clamp(Math.Max(last, first), first, slotCount - 1);
            for (var i = first; i <= last; i++)
                used[i] = true;
            spans.Add((a, day, first, last));
        }

        // Satırlar: boş dilim serileri CompactFrom ve üstündeyse tek boşluk satırı, değilse dilim başına bir satır
        var rows = new List<CalendarRow>();
        var slotRow = new int[slotCount];
        for (var i = 0; i < slotCount;)
        {
            var run = 1;
            if (!used[i])
                while (i + run < slotCount && !used[i + run])
                    run++;
            if (!used[i] && run >= CompactFrom)
            {
                for (var k = 0; k < run; k++)
                    slotRow[i + k] = rows.Count;
                rows.Add(new CalendarRow(i, run, true, ToTime(rangeStart + i * SlotMinutes), ToTime(rangeStart + (i + run) * SlotMinutes)));
                i += run;
            }
            else
            {
                slotRow[i] = rows.Count;
                rows.Add(new CalendarRow(i, 1, false, ToTime(rangeStart + i * SlotMinutes), ToTime(rangeStart + (i + 1) * SlotMinutes)));
                i++;
            }
        }

        var blocks = spans
            .Select(s => new CalendarBlock(s.A, s.Day, slotRow[s.First] + 2, slotRow[s.Last] - slotRow[s.First] + 1))
            .ToList();

        var open = new bool[7, rows.Count];
        for (var d = 0; d < 7; d++)
        {
            var has = hoursByDay.TryGetValue(days[d].DayOfWeek, out var h) && h.IsOpen;
            for (var r = 0; r < rows.Count; r++)
                open[d, r] = has && rows[r].Start >= h!.OpenTime && rows[r].Start < h.CloseTime;
        }

        return new WeekCalendar
        {
            WeekStart = week.WeekStart, Days = days, Rows = rows, Blocks = blocks, Open = open,
            RangeStart = ToTime(rangeStart), RangeEnd = ToTime(rangeEnd)
        };
    }

    private static int Minutes(TimeOnly t) => t.Hour * 60 + t.Minute;

    private static TimeOnly ToTime(int minutes) => minutes >= 24 * 60 ? new TimeOnly(23, 59) : new TimeOnly(minutes / 60, minutes % 60);
}

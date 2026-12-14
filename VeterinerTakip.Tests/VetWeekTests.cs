using VeterinerTakip.Helpers;
using VeterinerTakip.Models;
using VeterinerTakip.Services;

namespace VeterinerTakip.Tests;

// Hekim paneli haftalık takvim: servis sorgusu (GetVetWeekAsync, ResolveWeekStart) ve satır / blok yerleşimi (WeekCalendarLayout).
// Sabit tarihler kullanılır: bugün Çarşamba 16.12.2026, hafta Pazartesi 14.12.2026 - Pazar 20.12.2026.
public sealed class VetWeekTests : IDisposable
{
    private static readonly DateOnly Today = new(2026, 12, 16);
    private static readonly DateOnly Monday = new(2026, 12, 14);
    private static readonly DateTime MondayStart = new(2026, 12, 14, 0, 0, 0);

    private readonly BookingTestDb _db = new();

    public void Dispose() => _db.Dispose();

    private Task<VetWeek?> WeekAsync(UserScope scope, string? week = null) =>
        _db.NewService().GetVetWeekAsync(scope, week, Today);

    private int Add(DateTime start, AppointmentStatus status = AppointmentStatus.Onaylandi, int? vetId = null, int? petId = null, int minutes = 30) =>
        _db.AddExistingAppointment(start, status, petId: petId ?? _db.PetId, vetId: vetId, durationMinutes: minutes);

    // ================= Hafta başlangıcı =================

    [Theory]
    [InlineData("2026-12-14", "2026-12-14")]   // Pazartesi kendisi
    [InlineData("2026-12-16", "2026-12-14")]   // haftanın ortası
    [InlineData("2026-12-20", "2026-12-14")]   // Pazar aynı haftanın sonudur
    [InlineData("2026-12-21", "2026-12-21")]   // sonraki Pazartesi
    [InlineData("2026-12-13", "2026-12-07")]   // önceki Pazar önceki haftadır
    public void ValidWeek_ResolvesToThatWeeksMonday(string week, string expectedMonday)
    {
        Assert.Equal(DateOnly.Parse(expectedMonday), AppointmentService.ResolveWeekStart(week, Today));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("abc")]
    [InlineData("2026-13-40")]
    [InlineData("14.12.2026")]
    [InlineData("12/21/2026")]
    [InlineData("1999-01-01")]
    [InlineData("9999-12-31")]
    [InlineData("2026-12-21; DROP TABLE Appointments")]
    public void EmptyOrInvalidWeek_FallsBackToTheCurrentWeek(string? week)
    {
        Assert.Equal(Monday, AppointmentService.ResolveWeekStart(week, Today));
    }

    [Fact]
    public async Task InvalidWeekParameter_GivesTheCurrentWeekOfTheService()
    {
        var result = await WeekAsync(_db.Vet, "nonsense");

        Assert.Equal(Monday, result!.WeekStart);
        Assert.Equal(new DateOnly(2026, 12, 20), result.WeekEnd);
    }

    // ================= Sadece kendi randevuları =================

    [Fact]
    public async Task OnlyTheLoggedInVetsOwnAppointments_AreReturned()
    {
        var mine = Add(MondayStart.AddHours(10), vetId: _db.VetId);
        Add(MondayStart.AddHours(11), vetId: _db.SecondVetId);

        var result = await WeekAsync(_db.Vet);

        Assert.Equal(new[] { mine }, result!.Appointments.Select(a => a.Id));
        Assert.All(result.Appointments, a => Assert.Equal(_db.VetId, a.VeterinarianId));
    }

    [Fact]
    public async Task TheOtherVet_SeesOnlyTheirOwn_NotTheFirstVets()
    {
        Add(MondayStart.AddHours(10), vetId: _db.VetId);
        var theirs = Add(MondayStart.AddHours(11), vetId: _db.SecondVetId);

        var result = await WeekAsync(_db.SecondVet);

        Assert.Equal(new[] { theirs }, result!.Appointments.Select(a => a.Id));
    }

    // Hekimin kendi hayvanının başka hekimdeki randevusu randevu listesinde görünür ama takvimde yer almaz
    [Fact]
    public async Task AppointmentOfTheVetsOwnPetAtAnotherVet_IsNotShown()
    {
        using (var db = _db.NewContext())
        {
            db.Users.Add(new ApplicationUser { Id = "vet-user-1", UserName = "hekim@test.local", Email = "hekim@test.local", FirstName = "Ayşe", LastName = "Hekim" });
            var pet = new Pet { OwnerId = "vet-user-1", Name = "Boncuk", Species = "Kedi", BirthDate = new(2021, 1, 1), WeightKg = 4m };
            db.Pets.Add(pet);
            db.SaveChanges();
            _db.AddExistingAppointment(MondayStart.AddHours(10), AppointmentStatus.Onaylandi, petId: pet.Id, vetId: _db.SecondVetId);
        }

        var listed = await _db.NewService().GetListAsync(_db.Vet);
        var result = await WeekAsync(_db.Vet);

        Assert.Single(listed);          // normal listede görünür (hayvanın sahibi olarak)
        Assert.Empty(result!.Appointments);
    }

    [Theory]
    [InlineData(AppointmentStatus.Bekliyor)]
    [InlineData(AppointmentStatus.Onaylandi)]
    [InlineData(AppointmentStatus.Tamamlandi)]
    public async Task PendingApprovedAndCompleted_AreShown(AppointmentStatus status)
    {
        Add(MondayStart.AddHours(10), status);

        var result = await WeekAsync(_db.Vet);

        Assert.Single(result!.Appointments);
    }

    [Theory]
    [InlineData(AppointmentStatus.Iptal)]
    [InlineData(AppointmentStatus.Reddedildi)]
    public async Task CancelledAndRejected_AreNotShown(AppointmentStatus status)
    {
        Add(MondayStart.AddHours(10), status);

        var result = await WeekAsync(_db.Vet);

        Assert.Empty(result!.Appointments);
    }

    [Fact]
    public async Task ResultCarriesVetName_ClinicName_AndClinicHours()
    {
        var result = await WeekAsync(_db.Vet);

        Assert.Equal("Vet. Hekim Ayşe Hekim", result!.VeterinarianName);
        Assert.Equal("Test Kliniği", result.ClinicName);
        Assert.Equal(3, result.ClinicHours.Count);
    }

    [Fact]
    public async Task UserWithoutAVetRecord_GetsNull()
    {
        Assert.Null(await WeekAsync(_db.Owner));
        Assert.Null(await WeekAsync(_db.Admin));
    }

    // ================= Hafta sınırları =================

    [Fact]
    public async Task WeekRange_IncludesMondayMidnight_AndSundayLateEvening()
    {
        var mondayMidnight = Add(MondayStart);
        var sundayLate = Add(new DateTime(2026, 12, 20, 23, 45, 0), minutes: 15);

        var result = await WeekAsync(_db.Vet);

        Assert.Equal(new[] { mondayMidnight, sundayLate }.Order(), result!.Appointments.Select(a => a.Id).Order());
    }

    [Fact]
    public async Task WeekRange_ExcludesPreviousSundayLateEvening_AndNextMondayMidnight()
    {
        Add(new DateTime(2026, 12, 13, 23, 45, 0), minutes: 15);
        Add(new DateTime(2026, 12, 21, 0, 0, 0));
        var inside = Add(new DateTime(2026, 12, 17, 9, 0, 0));

        var result = await WeekAsync(_db.Vet);

        Assert.Equal(new[] { inside }, result!.Appointments.Select(a => a.Id));
    }

    [Fact]
    public async Task OtherWeeks_ShowTheirOwnAppointments_AndAreOrderedByTime()
    {
        var nextLate = Add(new DateTime(2026, 12, 22, 15, 0, 0));
        var nextEarly = Add(new DateTime(2026, 12, 22, 9, 0, 0));
        Add(new DateTime(2026, 12, 16, 9, 0, 0));

        var next = await WeekAsync(_db.Vet, "2026-12-21");
        var previous = await WeekAsync(_db.Vet, "2026-12-07");

        Assert.Equal(new DateOnly(2026, 12, 21), next!.WeekStart);
        Assert.Equal(new[] { nextEarly, nextLate }, next.Appointments.Select(a => a.Id));
        Assert.Empty(previous!.Appointments);
    }

    // ================= Takvim yerleşimi =================

    private WeekCalendar Layout(params (DateTime Start, int Minutes)[] appointments)
    {
        foreach (var (start, minutes) in appointments)
            Add(start, minutes: minutes);
        return WeekCalendarLayout.Build(WeekAsync(_db.Vet).GetAwaiter().GetResult()!);
    }

    [Fact]
    public void Layout_HasSevenDaysStartingOnMonday()
    {
        var cal = Layout();

        Assert.Equal(7, cal.Days.Count);
        Assert.Equal(DayOfWeek.Monday, cal.Days[0].DayOfWeek);
        Assert.Equal(DayOfWeek.Sunday, cal.Days[6].DayOfWeek);
    }

    // Klinik Pzt/Salı 09:00-17:00; randevu yoksa 32 dilim, hepsi boş: tek dar satıra sıkışır
    [Fact]
    public void Layout_WithoutAppointments_CollapsesTheWholeDayIntoOneGapRow()
    {
        var cal = Layout();

        var row = Assert.Single(cal.Rows);
        Assert.True(row.IsGap);
        Assert.Equal((new TimeOnly(9, 0), new TimeOnly(17, 0), 32), (row.Start, row.End, row.SlotCount));
    }

    [Fact]
    public void Layout_AppointmentBlockSpansItsDuration_AndEmptyRunsStayCompact()
    {
        // Pazartesi 10:00-11:00 (4 dilim): 09:00-10:00 boş (4 dilim) -> boşluk, 4 dilim blok, 11:00-17:00 boş (24 dilim) -> boşluk
        var cal = Layout((MondayStart.AddHours(10), 60));

        Assert.Equal(new[] { true, false, false, false, false, true }, cal.Rows.Select(r => r.IsGap));
        var block = Assert.Single(cal.Blocks);
        Assert.Equal((0, 3, 4), (block.DayIndex, block.Row, block.RowSpan));   // satır 1 başlık, 2 boşluk, blok 3'ten başlar
        Assert.Equal(new TimeOnly(10, 0), cal.Rows[block.Row - 2].Start);
    }

    [Fact]
    public void Layout_ShortEmptyRuns_KeepNormalSlotRows()
    {
        // 09:00-09:30 ve 10:00-10:30 randevuları arasında 2 boş dilim (09:30-10:00): sıkıştırılmaz
        var cal = Layout((MondayStart.AddHours(9), 30), (MondayStart.AddHours(10), 30));

        Assert.False(cal.Rows[2].IsGap);
        Assert.False(cal.Rows[3].IsGap);
        Assert.Equal(new TimeOnly(9, 30), cal.Rows[2].Start);
        Assert.Equal(6, cal.Rows.Count(r => !r.IsGap));
    }

    [Fact]
    public void Layout_TwoDays_ShareTheSameRows()
    {
        var cal = Layout((MondayStart.AddHours(10), 30), (MondayStart.AddDays(2).AddHours(10), 30));

        Assert.Equal(2, cal.Blocks.Count);
        Assert.Equal(cal.Blocks[0].Row, cal.Blocks[1].Row);
        Assert.Equal((0, 2), (cal.Blocks[0].DayIndex, cal.Blocks[1].DayIndex));
    }

    [Fact]
    public void Layout_FifteenMinuteAppointment_IsOneRow()
    {
        var cal = Layout((MondayStart.AddHours(10), 15));

        Assert.Equal(1, Assert.Single(cal.Blocks).RowSpan);
    }

    [Fact]
    public void Layout_ClosedDays_AreMarkedClosed_OpenDaysOpen()
    {
        var cal = Layout((MondayStart.AddHours(10), 30));
        var row = Array.FindIndex(cal.Rows.ToArray(), r => !r.IsGap);

        Assert.True(cal.Open[0, row]);    // Pazartesi açık
        Assert.True(cal.Open[1, row]);    // Salı açık
        Assert.False(cal.Open[2, row]);   // Çarşamba için çalışma saati kaydı yok
        Assert.False(cal.Open[6, row]);   // Pazar kapalı
    }

    [Fact]
    public void Layout_AppointmentOutsideClinicHours_ExtendsTheVisibleRange()
    {
        var cal = Layout((MondayStart.AddHours(7), 30));

        Assert.Equal(new TimeOnly(7, 0), cal.RangeStart);
        Assert.Equal(new TimeOnly(17, 0), cal.RangeEnd);
        Assert.False(cal.Open[0, cal.Blocks[0].Row - 2]);   // 07:00 klinik saatlerinin dışında
    }
}

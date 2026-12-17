using VeterinerTakip.Models;
using VeterinerTakip.Services;

namespace VeterinerTakip.Tests;

// Hayvan detayındaki "Kilo geçmişi" tablosunun kullandığı WeightHistory.Build testleri:
// sadece kilo ölçülmüş muayene notları, en yeni üstte, önceki ölçüme göre fark, ilk ölçümde fark yok.
public class WeightHistoryTests
{
    private static int _nextId = 1;

    private static Appointment Visit(DateTime start, decimal? weight, bool withNote = true, string vetName = "Ayşe") => new()
    {
        Id = _nextId++,
        StartTime = start,
        Veterinarian = new Veterinarian { Title = "Dr.", FirstName = vetName, LastName = "Kaya" },
        ExaminationNote = withNote ? new ExaminationNote { Diagnosis = "Kontrol", MeasuredWeightKg = weight } : null
    };

    [Fact]
    public void Empty_WhenNoAppointments()
    {
        Assert.Empty(WeightHistory.Build(Array.Empty<Appointment>()));
    }

    [Fact]
    public void Skips_AppointmentsWithoutNoteOrWeight()
    {
        var list = WeightHistory.Build(new[]
        {
            Visit(new DateTime(2026, 10, 1, 10, 0, 0), null, withNote: false),
            Visit(new DateTime(2026, 11, 1, 10, 0, 0), null),
            Visit(new DateTime(2026, 12, 1, 10, 0, 0), 4.2m)
        });

        var only = Assert.Single(list);
        Assert.Equal(4.2m, only.WeightKg);
        Assert.Null(only.ChangeKg);
    }

    [Fact]
    public void NewestFirst_WithChangeFromPreviousMeasurement()
    {
        // Giriş sırası karışık: Build tarih sırasına göre farkı hesaplamalı
        var list = WeightHistory.Build(new[]
        {
            Visit(new DateTime(2026, 11, 10, 9, 0, 0), 5.0m),
            Visit(new DateTime(2026, 9, 5, 9, 0, 0), 4.5m),
            Visit(new DateTime(2026, 12, 12, 9, 0, 0), 4.8m)
        });

        Assert.Equal(new[] { new DateTime(2026, 12, 12, 9, 0, 0), new DateTime(2026, 11, 10, 9, 0, 0), new DateTime(2026, 9, 5, 9, 0, 0) },
            list.Select(e => e.Date));
        Assert.Equal(new decimal?[] { -0.2m, 0.5m, null }, list.Select(e => e.ChangeKg));
    }

    [Fact]
    public void ChangeSkipsVisitsWithoutWeight()
    {
        // Aradaki kilosu ölçülmemiş muayene farkı bozmaz: fark bir önceki ÖLÇÜME göredir
        var list = WeightHistory.Build(new[]
        {
            Visit(new DateTime(2026, 9, 1, 9, 0, 0), 10m),
            Visit(new DateTime(2026, 10, 1, 9, 0, 0), null),
            Visit(new DateTime(2026, 11, 1, 9, 0, 0), 9.25m)
        });

        Assert.Equal(2, list.Count);
        Assert.Equal(-0.75m, list[0].ChangeKg);
    }

    [Fact]
    public void SameWeight_GivesZeroChange_AndKeepsVetName()
    {
        var list = WeightHistory.Build(new[]
        {
            Visit(new DateTime(2026, 9, 1, 9, 0, 0), 3m, vetName: "Ali"),
            Visit(new DateTime(2026, 10, 1, 9, 0, 0), 3m, vetName: "Zeynep")
        });

        Assert.Equal(0m, list[0].ChangeKg);
        Assert.Equal("Dr. Zeynep Kaya", list[0].VeterinarianName);
        Assert.Equal("Dr. Ali Kaya", list[1].VeterinarianName);
    }

    [Fact]
    public void SameStartTime_OrderedById()
    {
        var t = new DateTime(2026, 12, 1, 9, 0, 0);
        var first = Visit(t, 2m);
        var second = Visit(t, 2.5m);

        var list = WeightHistory.Build(new[] { second, first });

        Assert.Equal(2.5m, list[0].WeightKg);
        Assert.Equal(0.5m, list[0].ChangeKg);
        Assert.Null(list[1].ChangeKg);
    }
}

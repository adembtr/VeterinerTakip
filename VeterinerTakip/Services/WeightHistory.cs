using VeterinerTakip.Models;

namespace VeterinerTakip.Services;

// Hayvan detayındaki kilo geçmişi satırı: muayene tarihi, ölçülen kilo ve bir önceki ölçüme göre fark.
// İlk (en eski) ölçümde karşılaştırılacak değer olmadığı için ChangeKg null olur.
public record WeightHistoryEntry(DateTime Date, decimal WeightKg, decimal? ChangeKg, string? VeterinarianName);

// Muayene notlarındaki "Ölçülen Kilo" değerlerinden kilo geçmişi üretir. Veriyi kendisi sorgulamaz;
// PetService.GetDetailsAsync'in yetkiye göre süzdüğü randevuları alır (veteriner sadece kendi ölçümlerini görür).
public static class WeightHistory
{
    public static List<WeightHistoryEntry> Build(IEnumerable<Appointment> appointments)
    {
        var measured = appointments
            .Where(a => a.ExaminationNote?.MeasuredWeightKg != null)
            .OrderBy(a => a.StartTime)
            .ThenBy(a => a.Id);

        var entries = new List<WeightHistoryEntry>();
        decimal? previous = null;
        foreach (var a in measured)
        {
            var weight = a.ExaminationNote!.MeasuredWeightKg!.Value;
            entries.Add(new WeightHistoryEntry(a.StartTime, weight, weight - previous, a.Veterinarian?.FullName));
            previous = weight;
        }

        entries.Reverse(); // en yeni ölçüm en üstte
        return entries;
    }
}

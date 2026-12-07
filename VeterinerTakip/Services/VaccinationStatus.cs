using System.ComponentModel.DataAnnotations;

namespace VeterinerTakip.Services;

// Aşı kaydının durumu veritabanında tutulmaz; bugünün tarihine göre her seferinde hesaplanır
public enum VaccinationStatus
{
    [Display(Name = "Gecikti")] Gecikti,        // sonraki doz tarihi geçti, yenisi yapılmadı
    [Display(Name = "Yaklaşıyor")] Yaklasiyor,  // sonraki doza 30 gün veya daha az var
    [Display(Name = "Planlandı")] Planlandi,    // sonraki doz 30 günden daha ileride
    [Display(Name = "Tek doz")] TekDoz,         // sonraki doz tarihi yok
    [Display(Name = "Yenilendi")] Yenilendi     // aynı aşının daha sonraki bir kaydı var
}

// Aşı kaydı + hesaplanan durum (sayfalar ve ileride API/MCP için)
public record VaccinationItem(
    int Id,
    int PetId,
    string PetName,
    string VaccineName,
    DateOnly DateGiven,
    DateOnly? NextDueDate,
    string? Notes,
    VaccinationStatus Status,
    int? DaysUntilDue)
{
    public string StatusText => Status switch
    {
        VaccinationStatus.Gecikti => "Gecikti",
        VaccinationStatus.Yaklasiyor => "Yaklaşıyor",
        VaccinationStatus.Planlandi => "Planlandı",
        VaccinationStatus.TekDoz => "Tek doz",
        _ => "Yenilendi"
    };

    // Bootstrap rozet rengi
    public string StatusCss => Status switch
    {
        VaccinationStatus.Gecikti => "bg-danger",
        VaccinationStatus.Yaklasiyor => "bg-warning text-dark",
        VaccinationStatus.Planlandi => "bg-info text-dark",
        VaccinationStatus.TekDoz => "bg-secondary",
        _ => "bg-success"
    };
}

public static class VaccinationStatusCalculator
{
    public const int UpcomingDays = 30;

    // records: aynı hayvanın tüm aşı kayıtları (yenilenme kontrolü için)
    public static VaccinationStatus Compute(Models.Vaccination v, IEnumerable<Models.Vaccination> records, DateOnly today)
    {
        bool renewed = records.Any(o => o.Id != v.Id
            && o.PetId == v.PetId
            && string.Equals(o.VaccineName.Trim(), v.VaccineName.Trim(), StringComparison.CurrentCultureIgnoreCase)
            && o.DateGiven > v.DateGiven);
        if (renewed)
            return VaccinationStatus.Yenilendi;
        if (v.NextDueDate == null)
            return VaccinationStatus.TekDoz;
        if (v.NextDueDate < today)
            return VaccinationStatus.Gecikti;
        if (v.NextDueDate.Value.DayNumber - today.DayNumber <= UpcomingDays)
            return VaccinationStatus.Yaklasiyor;
        return VaccinationStatus.Planlandi;
    }

    public static List<VaccinationItem> ToItems(IEnumerable<Models.Vaccination> records, string petName, DateOnly today)
    {
        var list = records.ToList();
        return list
            .OrderByDescending(v => v.DateGiven)
            .Select(v => new VaccinationItem(v.Id, v.PetId, petName, v.VaccineName, v.DateGiven, v.NextDueDate, v.Notes,
                Compute(v, list, today),
                v.NextDueDate.HasValue ? v.NextDueDate.Value.DayNumber - today.DayNumber : null))
            .ToList();
    }
}

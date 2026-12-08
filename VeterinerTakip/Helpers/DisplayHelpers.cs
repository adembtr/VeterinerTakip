using VeterinerTakip.Models;

namespace VeterinerTakip.Helpers;

// Görünümlerde tekrar eden küçük gösterim yardımcıları
public static class DisplayHelpers
{
    public static string StatusText(AppointmentStatus status) => status switch
    {
        AppointmentStatus.Bekliyor => "Bekliyor",
        AppointmentStatus.Onaylandi => "Onaylandı",
        AppointmentStatus.Reddedildi => "Reddedildi",
        AppointmentStatus.Tamamlandi => "Tamamlandı",
        _ => "İptal"
    };

    public static string StatusCss(AppointmentStatus status) => status switch
    {
        AppointmentStatus.Bekliyor => "bg-warning text-dark",
        AppointmentStatus.Onaylandi => "bg-primary",
        AppointmentStatus.Reddedildi => "bg-danger",
        AppointmentStatus.Tamamlandi => "bg-success",
        _ => "bg-secondary"
    };

    // _StatusBadge için durum anahtarı (CSS: vt-status--pending vb.)
    public static string StatusKey(AppointmentStatus status) => status switch
    {
        AppointmentStatus.Bekliyor => "pending",
        AppointmentStatus.Onaylandi => "approved",
        AppointmentStatus.Reddedildi => "rejected",
        AppointmentStatus.Tamamlandi => "completed",
        _ => "cancelled"
    };

    // Avatar için baş harfler: "Kerem Aydoğan" -> "KA"
    public static string Initials(string? name)
    {
        var parts = (name ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(p => !p.EndsWith('.')) // "Vet. Hek." gibi unvanları atla
            .ToArray();
        if (parts.Length == 0) return "?";
        var first = char.ToUpper(parts[0][0], new System.Globalization.CultureInfo("tr-TR"));
        if (parts.Length == 1) return first.ToString();
        var last = char.ToUpper(parts[^1][0], new System.Globalization.CultureInfo("tr-TR"));
        return $"{first}{last}";
    }

    // Avatar renk tonu (1-5); aynı isim her zaman aynı tonu alır
    public static int AvatarTone(string? name) => (name ?? string.Empty).Sum(c => (int)c) % 5 + 1;

    public static string GenderText(PetGender gender) => gender switch
    {
        PetGender.Male => "Erkek",
        PetGender.Female => "Dişi",
        _ => "Bilinmiyor"
    };

    // Fotoğrafı olmayan hayvan için türüne göre simge
    public static string SpeciesIcon(string species)
    {
        var s = species.ToLowerInvariant();
        if (s.Contains("kedi")) return "🐱";
        if (s.Contains("köpek")) return "🐶";
        if (s.Contains("kuş") || s.Contains("papağan")) return "🐦";
        if (s.Contains("tavşan")) return "🐰";
        if (s.Contains("hamster")) return "🐹";
        if (s.Contains("kaplumbağa")) return "🐢";
        if (s.Contains("balık")) return "🐟";
        return "🐾";
    }

    // Yaş: "2 yaş 3 ay" / "5 ay"
    public static string Age(DateOnly birthDate)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        int months = (today.Year - birthDate.Year) * 12 + today.Month - birthDate.Month - (today.Day < birthDate.Day ? 1 : 0);
        if (months < 0) return "-";
        if (months < 12) return $"{months} ay";
        return months % 12 == 0 ? $"{months / 12} yaş" : $"{months / 12} yaş {months % 12} ay";
    }
}

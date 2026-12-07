using System.ComponentModel.DataAnnotations;

namespace VeterinerTakip.Models;

// Veritabanında metin olarak saklanır (ör. "Bekliyor").
public enum AppointmentStatus
{
    [Display(Name = "Bekliyor")] Bekliyor,
    [Display(Name = "Onaylandı")] Onaylandi,
    [Display(Name = "Reddedildi")] Reddedildi,
    [Display(Name = "Tamamlandı")] Tamamlandi,
    [Display(Name = "İptal")] Iptal
}

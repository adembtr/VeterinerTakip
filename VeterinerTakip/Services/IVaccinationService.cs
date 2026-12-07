using VeterinerTakip.Models;

namespace VeterinerTakip.Services;

// Aşı kayıtları. Erişim: hayvanın sahibi, o hayvanın randevusu olan veteriner ve admin (hayvanı görebilen herkes).
public interface IVaccinationService
{
    // Bir hayvanın aşıları (durum hesaplanmış); hayvan görünmüyorsa null
    Task<List<VaccinationItem>?> GetForPetAsync(UserScope scope, int petId);
    // Görülebilen tüm hayvanların aşıları ("Aşı takvimim"); onlyActionable: sadece gecikmiş ve yaklaşanlar
    Task<List<VaccinationItem>> GetScheduleAsync(UserScope scope, bool onlyActionable = false);
    Task<Vaccination?> GetByIdAsync(UserScope scope, int id);

    Task<ServiceResult<Vaccination>> CreateAsync(UserScope scope, Vaccination vaccination);
    Task<ServiceResult> UpdateAsync(UserScope scope, Vaccination vaccination);
    Task<ServiceResult<int>> DeleteAsync(UserScope scope, int id); // Value = hayvanın Id'si (geri dönmek için)
}

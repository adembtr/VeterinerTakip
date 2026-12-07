using VeterinerTakip.Models;

namespace VeterinerTakip.Services;

public interface IClinicService
{
    Task<List<Clinic>> GetAllAsync();
    Task<Clinic?> GetByIdAsync(int id);
    // Çalışma saatleri, aktif hizmetler ve hekimlerle birlikte (detay sayfaları için)
    Task<Clinic?> GetDetailsAsync(int id);
    Task<ServiceResult<Clinic>> CreateAsync(Clinic clinic);
    Task<ServiceResult> UpdateAsync(Clinic clinic);
    Task<ServiceResult> DeleteAsync(int id);

    // Haftanın 7 günü (Pazartesi'den başlayarak); kaydı olmayan gün "kapalı" olarak döner
    Task<List<ClinicWorkingHour>> GetWorkingHoursAsync(int clinicId);
    Task<ServiceResult> UpdateWorkingHoursAsync(int clinicId, IReadOnlyList<ClinicWorkingHour> hours);
}

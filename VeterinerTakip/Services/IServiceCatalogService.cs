using VeterinerTakip.Models;

namespace VeterinerTakip.Services;

// Kliniklerin sunduğu hizmetler (muayene, aşı, kısırlaştırma ...)
public interface IServiceCatalogService
{
    Task<List<Service>> GetAllAsync(int? clinicId = null, bool onlyActive = false);
    Task<Service?> GetByIdAsync(int id);
    Task<ServiceResult<Service>> CreateAsync(Service service);
    // Hizmetin kliniği değiştirilemez; diğer alanlar güncellenir
    Task<ServiceResult> UpdateAsync(Service service);
    // Randevusu olan hizmet silinmez, pasif yapılır
    Task<ServiceResult> DeleteAsync(int id);
}

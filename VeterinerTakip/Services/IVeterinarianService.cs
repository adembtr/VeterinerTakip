using VeterinerTakip.Models;

namespace VeterinerTakip.Services;

public interface IVeterinarianService
{
    // Filtreler isteğe bağlı: kliniğe, uzmanlık alanına ve verebildiği hizmete göre
    Task<List<Veterinarian>> SearchAsync(int? clinicId = null, int? specialtyId = null, int? serviceId = null);
    // Klinik, uzmanlıklar, hizmetler, müsaitlikler ve kullanıcı hesabıyla birlikte
    Task<Veterinarian?> GetDetailsAsync(int id);

    // Hekimi ve giriş hesabını birlikte oluşturur. E-posta mevcut bir hesaba aitse o hesap hekime bağlanır.
    Task<ServiceResult<Veterinarian>> CreateAsync(Veterinarian vet, IEnumerable<int> specialtyIds,
        IEnumerable<int> serviceIds, string accountEmail, string? accountPassword);
    Task<ServiceResult> UpdateAsync(Veterinarian vet, IEnumerable<int> specialtyIds, IEnumerable<int> serviceIds);
    Task<ServiceResult> DeleteAsync(int id);

    Task<ServiceResult<VetAvailability>> AddAvailabilityAsync(int vetId, DayOfWeek day, TimeOnly start, TimeOnly end);
    Task<ServiceResult> RemoveAvailabilityAsync(int vetId, int availabilityId);
}

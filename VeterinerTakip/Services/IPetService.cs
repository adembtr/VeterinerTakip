using VeterinerTakip.Models;

namespace VeterinerTakip.Services;

// Evcil hayvan işlemleri. Her metot UserScope alır: üye sadece kendi hayvanlarını, veteriner kendi randevularındaki
// hayvanları (salt okunur), admin hepsini görür. Görünmeyen kayıt "bulunamadı" döner (başkasının kaydı var mı belli olmaz).
public interface IPetService
{
    Task<List<Pet>> GetListAsync(UserScope scope, string? species = null, string? name = null);
    Task<List<string>> GetSpeciesAsync(UserScope scope);
    // Sahip, aşılar, randevular (hizmet, hekim, muayene notu) ile birlikte
    Task<Pet?> GetDetailsAsync(UserScope scope, int id);
    bool CanEdit(UserScope scope, Pet pet);

    // ownerId: sadece admin başka bir üye adına ekleyebilir; diğerleri için kendi Id'si kullanılır
    Task<ServiceResult<Pet>> CreateAsync(UserScope scope, Pet pet, string? ownerId, IFormFile? photo);
    Task<ServiceResult> UpdateAsync(UserScope scope, Pet pet, IFormFile? photo, bool removePhoto);
    Task<ServiceResult> DeleteAsync(UserScope scope, int id);
}

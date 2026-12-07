namespace VeterinerTakip.Services;

// Yönetim panelindeki kullanıcı listesi için sade veri (entity yerine DTO)
public record UserListItem(
    string Id,
    string FullName,
    string Email,
    string? Role,
    int PetCount,
    string? VeterinarianName,
    DateTime CreatedAt);

public interface IUserAdminService
{
    // query: ad, soyad veya e-postada arama; role: sadece o roldeki kullanıcılar
    Task<List<UserListItem>> SearchAsync(string? query, string? role);
    // Admin ile Üye arasında rol değiştirir. Veteriner rolü hekim kaydı üzerinden yönetilir.
    Task<ServiceResult> ChangeRoleAsync(string userId, string newRole, string currentUserId);
    Task<ServiceResult> DeleteAsync(string userId, string currentUserId);
}

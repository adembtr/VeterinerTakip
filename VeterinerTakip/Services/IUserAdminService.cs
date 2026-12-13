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

// Kullanıcı listesinde izin verilen sıralama anahtarları (beyaz liste)
public static class UserSortKeys
{
    public const string Name = "name", Email = "email", Role = "role", Date = "date";
    public static readonly string[] All = { Name, Email, Role, Date };
}

public interface IUserAdminService
{
    // query: ad, soyad veya e-postada arama; role: sadece o roldeki kullanıcılar
    Task<List<UserListItem>> SearchAsync(string? query, string? role);
    // Yönetim listesi: aynı arama / rol filtresi + sunucu tarafında sayfalama ve sıralama.
    // sort: UserSortKeys içindeki anahtarlardan biri (geçersizse "name"); dir: "asc" / "desc" (geçersizse anahtarın varsayılanı).
    Task<PagedResult<UserListItem>> SearchPagedAsync(string? query, string? role, string? sort, string? dir, int? page,
        int pageSize = PagedResult<UserListItem>.DefaultPageSize);
    // Admin ile Üye arasında rol değiştirir. Veteriner rolü hekim kaydı üzerinden yönetilir.
    Task<ServiceResult> ChangeRoleAsync(string userId, string newRole, string currentUserId);
    Task<ServiceResult> DeleteAsync(string userId, string currentUserId);
}

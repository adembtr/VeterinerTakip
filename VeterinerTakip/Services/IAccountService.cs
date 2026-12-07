using VeterinerTakip.Models;

namespace VeterinerTakip.Services;

public interface IAccountService
{
    // Yeni üye kaydı: hesap oluşturulur ve "Uye" rolü verilir
    Task<ServiceResult<ApplicationUser>> RegisterAsync(string firstName, string lastName, string email, string password);

    // Profil güncelleme; newPassword doluysa currentPassword ile şifre de değiştirilir
    Task<ServiceResult> UpdateProfileAsync(string userId, string firstName, string lastName, string email,
        string? phoneNumber, string? currentPassword, string? newPassword);
}

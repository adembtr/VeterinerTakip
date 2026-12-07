using Microsoft.AspNetCore.Identity;
using VeterinerTakip.Data;
using VeterinerTakip.Models;

namespace VeterinerTakip.Services;

public class AccountService : IAccountService
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public AccountService(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public async Task<ServiceResult<ApplicationUser>> RegisterAsync(string firstName, string lastName, string email, string password)
    {
        email = email.Trim();
        var user = new ApplicationUser
        {
            UserName = email, // giriş e-posta ile yapılır
            Email = email,
            FirstName = firstName.Trim(),
            LastName = lastName.Trim(),
            CreatedAt = DateTime.Now
        };

        // Hesap ve rol birlikte kaydedilir: rol eklenemezse hesap da oluşmaz
        await using var transaction = await _db.Database.BeginTransactionAsync();

        var created = await _userManager.CreateAsync(user, password);
        if (!created.Succeeded)
            return ServiceResult<ApplicationUser>.Invalid(ToMessage(created), FieldOf(created));

        var roleResult = await _userManager.AddToRoleAsync(user, Roles.Uye);
        if (!roleResult.Succeeded)
            return ServiceResult<ApplicationUser>.Invalid(ToMessage(roleResult));

        await transaction.CommitAsync();
        return ServiceResult<ApplicationUser>.Ok(user, "Kaydınız oluşturuldu. Hoş geldiniz!");
    }

    public async Task<ServiceResult> UpdateProfileAsync(string userId, string firstName, string lastName, string email,
        string? phoneNumber, string? currentPassword, string? newPassword)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user == null)
            return ServiceResult.NotFound("Kullanıcı bulunamadı.");

        if (!string.IsNullOrEmpty(newPassword) && string.IsNullOrEmpty(currentPassword))
            return ServiceResult.Invalid("Şifrenizi değiştirmek için mevcut şifrenizi giriniz.", "CurrentPassword");

        // Şifre değişecekse önce mevcut şifre kontrol edilir; yanlışsa hiçbir alan kaydedilmez
        if (!string.IsNullOrEmpty(newPassword) && !await _userManager.CheckPasswordAsync(user, currentPassword!))
            return ServiceResult.Invalid("Mevcut şifre hatalı.", "CurrentPassword");

        email = email.Trim();
        if (!string.Equals(user.Email, email, StringComparison.OrdinalIgnoreCase))
        {
            var other = await _userManager.FindByEmailAsync(email);
            if (other != null && other.Id != user.Id)
                return ServiceResult.Invalid("Bu e-posta adresi başka bir hesapta kullanılıyor.", "Email");
            user.Email = email;
            user.UserName = email;
        }

        user.FirstName = firstName.Trim();
        user.LastName = lastName.Trim();
        user.PhoneNumber = string.IsNullOrWhiteSpace(phoneNumber) ? null : phoneNumber.Trim();

        var updated = await _userManager.UpdateAsync(user); // normalize alanları da günceller
        if (!updated.Succeeded)
            return ServiceResult.Invalid(ToMessage(updated), FieldOf(updated));

        if (!string.IsNullOrEmpty(newPassword))
        {
            var changed = await _userManager.ChangePasswordAsync(user, currentPassword!, newPassword);
            if (!changed.Succeeded)
                return ServiceResult.Invalid(ToMessage(changed), "CurrentPassword");
        }

        return ServiceResult.Ok("Profiliniz güncellendi.");
    }

    private static string ToMessage(IdentityResult result) =>
        string.Join(" ", result.Errors.Select(e => e.Description).Distinct());

    // Identity hata koduna göre hatanın gösterileceği form alanı
    private static string? FieldOf(IdentityResult result)
    {
        var code = result.Errors.FirstOrDefault()?.Code ?? "";
        if (code.Contains("Email") || code.Contains("UserName")) return "Email";
        if (code.Contains("Password")) return "Password";
        return null;
    }
}

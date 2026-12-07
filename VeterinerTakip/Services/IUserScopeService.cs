using System.Security.Claims;

namespace VeterinerTakip.Services;

public interface IUserScopeService
{
    // Giriş yapmış kullanıcıdan (çerez) yetki kapsamı oluşturur
    Task<UserScope> ForPrincipalAsync(ClaimsPrincipal principal);
    // Kullanıcı Id'sinden (ör. API anahtarı ile gelen istek) yetki kapsamı oluşturur; kullanıcı yoksa null
    Task<UserScope?> ForUserIdAsync(string userId);
}

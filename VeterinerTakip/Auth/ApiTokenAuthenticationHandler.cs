using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using VeterinerTakip.Dtos;
using VeterinerTakip.Models;
using VeterinerTakip.Services;

namespace VeterinerTakip.Auth;

// "Authorization: Bearer <anahtar>" başlığını doğrulayan kimlik doğrulama işleyicisi.
// Anahtar geçerliyse isteği anahtarın sahibi olan kullanıcı (ve rolleri) adına çalıştırır.
public class ApiTokenAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    private readonly IApiTokenService _tokens;
    private readonly UserManager<ApplicationUser> _userManager;

    public ApiTokenAuthenticationHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger,
        UrlEncoder encoder, IApiTokenService tokens, UserManager<ApplicationUser> userManager)
        : base(options, logger, encoder)
    {
        _tokens = tokens;
        _userManager = userManager;
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        string? header = Request.Headers.Authorization;
        if (string.IsNullOrEmpty(header) || !header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            return AuthenticateResult.NoResult(); // anahtar yok: anonim istek

        var token = await _tokens.ValidateAsync(header["Bearer ".Length..].Trim());
        if (token == null)
            return AuthenticateResult.Fail("Geçersiz veya iptal edilmiş API anahtarı.");

        var user = await _userManager.FindByIdAsync(token.UserId);
        if (user == null)
            return AuthenticateResult.Fail("Anahtarın sahibi bulunamadı.");

        // Çerezle giriş yapan kullanıcıyla aynı bilgiler: Id, e-posta, roller -> [Authorize(Roles=...)] ve servis kapsamı aynı çalışır
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Name, user.Email ?? user.Id),
            new("api_token_id", token.Id.ToString())
        };
        foreach (var role in await _userManager.GetRolesAsync(user))
            claims.Add(new Claim(ClaimTypes.Role, role));

        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, Scheme.Name));
        return AuthenticateResult.Success(new AuthenticationTicket(principal, Scheme.Name));
    }

    // Kimlik doğrulanamadı -> 401 (giriş sayfasına yönlendirme yok)
    protected override async Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status401Unauthorized;
        Response.Headers.WWWAuthenticate = "Bearer";
        var failure = (await HandleAuthenticateOnceSafeAsync()).Failure?.Message;
        var missing = Request.Path.StartsWithSegments("/mcp")
            ? "MCP sunucusu için API anahtarı gerekli (Authorization: Bearer vt_...). Anahtarı Profilim sayfasından oluşturabilirsiniz."
            : "Bu işlem için API anahtarı (Bearer token) veya giriş gerekli.";
        await Response.WriteAsJsonAsync(new ErrorDto(failure ?? missing));
    }

    // Kimlik doğru ama rol yetmiyor -> 403
    protected override async Task HandleForbiddenAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        await Response.WriteAsJsonAsync(new ErrorDto("Bu işlem için yetkiniz yok."));
    }
}

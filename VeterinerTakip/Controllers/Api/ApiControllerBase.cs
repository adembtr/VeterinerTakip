using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using VeterinerTakip.Dtos;
using VeterinerTakip.Services;

namespace VeterinerTakip.Controllers.Api;

// Tüm REST API denetleyicilerinin tabanı.
// Kimlik: çerez veya "Authorization: Bearer vt_..." (Program.cs -> ApiOrCookie şeması).
// İş kuralı yok: her uç ilgili servisi çağırır ve ServiceResult'ı HTTP durum koduna çevirir.
[ApiController]
[Authorize]
[Produces("application/json")]
[ApiErrorBody]
// Çerezle gelen istekler için CSRF koruması: kimlik çerezi SameSite=Lax (başka siteden POST'ta gönderilmez)
// ve gövdeli uçlar sadece application/json kabul eder. Bearer anahtarlı istekler zaten CSRF'e açık değildir.
[IgnoreAntiforgeryToken]
public abstract class ApiControllerBase : ControllerBase
{
    private UserScope? _scope;

    // İsteği yapan kullanıcının kapsamı (admin mi, hekim mi); servisler bütün filtrelemeyi buna göre yapar
    protected async Task<UserScope> GetScopeAsync() =>
        _scope ??= await HttpContext.RequestServices.GetRequiredService<IUserScopeService>().ForPrincipalAsync(User);

    // Servis hatası -> durum kodu + ortak hata gövdesi
    protected ActionResult Failure(ServiceResult result)
    {
        var message = result.Message ?? "İşlem gerçekleştirilemedi.";
        return result.Status switch
        {
            ResultStatus.ValidationError => BadRequest(new ErrorDto(message,
                result.Field == null ? null : new Dictionary<string, string[]> { [CamelCase(result.Field)] = new[] { message } })),
            ResultStatus.NotFound => NotFound(new ErrorDto(message)),
            ResultStatus.Forbidden => StatusCode(StatusCodes.Status403Forbidden, new ErrorDto(message)),
            ResultStatus.Conflict => Conflict(new ErrorDto(message)),
            _ => StatusCode(StatusCodes.Status500InternalServerError, new ErrorDto(message))
        };
    }

    protected ActionResult NotFoundError(string message = "Kayıt bulunamadı.") => NotFound(new ErrorDto(message));

    protected ActionResult ForbiddenError(string message = "Bu işlem için yetkiniz yok.") =>
        StatusCode(StatusCodes.Status403Forbidden, new ErrorDto(message));

    // [AuthorizeBeforeValidation] eylemlerinde yetki kontrolünden SONRA çağrılır: otomatik 400 ile aynı gövde
    protected IActionResult InvalidBody() =>
        HttpContext.RequestServices.GetRequiredService<IOptions<ApiBehaviorOptions>>().Value
            .InvalidModelStateResponseFactory(ControllerContext);

    protected ActionResult FieldError(string field, string message) =>
        BadRequest(new ErrorDto(message, new Dictionary<string, string[]> { [field] = new[] { message } }));

    private static string CamelCase(string name) =>
        name.Length == 0 ? name : char.ToLowerInvariant(name[0]) + name[1..];
}

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using VeterinerTakip.Dtos;

namespace VeterinerTakip.Controllers.Api;

// MVC'nin gövdesiz ürettiği istemci hatalarına (ör. JSON olmayan gövde -> 415) da ortak { message } gövdesi ekler
public class ApiErrorBodyAttribute : Attribute, IAlwaysRunResultFilter
{
    public void OnResultExecuting(ResultExecutingContext context)
    {
        if (context.Result is IClientErrorActionResult { StatusCode: int code } and not ObjectResult)
        {
            var message = code switch
            {
                StatusCodes.Status415UnsupportedMediaType => "İstek gövdesi JSON olmalıdır (Content-Type: application/json).",
                StatusCodes.Status404NotFound => "Kayıt bulunamadı.",
                StatusCodes.Status403Forbidden => "Bu işlem için yetkiniz yok.",
                StatusCodes.Status401Unauthorized => "Giriş veya API anahtarı gerekli.",
                StatusCodes.Status409Conflict => "İşlem mevcut verilerle çelişiyor.",
                _ => "İstek işlenemedi."
            };
            context.Result = new ObjectResult(new ErrorDto(message)) { StatusCode = code };
        }
    }

    public void OnResultExecuted(ResultExecutedContext context)
    {
    }
}

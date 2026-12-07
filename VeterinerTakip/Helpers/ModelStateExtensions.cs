using Microsoft.AspNetCore.Mvc.ModelBinding;
using VeterinerTakip.Services;

namespace VeterinerTakip.Helpers;

public static class ModelStateExtensions
{
    // Servis katmanından gelen iş kuralı hatasını forma ekler: alan adı varsa o alanın altında, yoksa özet kısmında görünür.
    // prefix: form alanları bir alt nesnedeyse (ör. "NewSlot.StartTime") alan adının önüne eklenir.
    public static void AddServiceError(this ModelStateDictionary modelState, ServiceResult result, string? prefix = null)
    {
        var key = result.Field == null ? string.Empty
            : string.IsNullOrEmpty(prefix) ? result.Field : $"{prefix}.{result.Field}";
        modelState.AddModelError(key, result.Message ?? "İşlem gerçekleştirilemedi.");
    }
}

using System.Globalization;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace VeterinerTakip.Helpers;

// API'deki tarih parametreleri sadece yyyy-MM-dd biçiminde kabul edilir.
// (Varsayılan bağlayıcı "09.12.2026" değerini sessizce 12 Eylül olarak okuyordu; belirsiz tarih yerine 400 dönülür.)
public class IsoDateModelBinder : IModelBinder
{
    public Task BindModelAsync(ModelBindingContext context)
    {
        var value = context.ValueProvider.GetValue(context.ModelName).FirstValue;
        if (string.IsNullOrWhiteSpace(value))
            return Task.CompletedTask; // boş: null kalır ([Required] ise zorunlu alan hatası)

        if (DateOnly.TryParseExact(value.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            context.Result = ModelBindingResult.Success(date);
        else
            context.ModelState.TryAddModelError(context.ModelName,
                $"'{value}' geçersiz tarih; yyyy-MM-dd biçiminde olmalıdır (ör. 2026-12-15).");
        return Task.CompletedTask;
    }
}

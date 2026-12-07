using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;

namespace VeterinerTakip.Helpers;

// MVC, int / bool / DateTime gibi boş olamayan alanlara kendiliğinden [Required] ekler ve mesajı İngilizce olur
// ("The Klinik field is required."). Bu sağlayıcı mesajı verilmemiş tüm [Required] kurallarına Türkçe mesaj verir.
public class TurkishValidationMetadataProvider : IValidationMetadataProvider
{
    private const string Message = "{0} alanı zorunludur.";

    public void CreateValidationMetadata(ValidationMetadataProviderContext context)
    {
        var validators = context.ValidationMetadata.ValidatorMetadata;
        var type = context.Key.ModelType;

        // Boş olamayan değer tipleri için Türkçe mesajlı [Required] (MVC'nin İngilizce olanının yerine geçer)
        if (type.IsValueType && Nullable.GetUnderlyingType(type) == null && !validators.OfType<RequiredAttribute>().Any())
            validators.Add(new RequiredAttribute { ErrorMessage = Message });

        foreach (var required in validators.OfType<RequiredAttribute>())
        {
            if (string.IsNullOrEmpty(required.ErrorMessage) && required.ErrorMessageResourceType == null)
                required.ErrorMessage = Message;
        }
    }
}

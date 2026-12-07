using Microsoft.AspNetCore.Mvc.ModelBinding;
using VeterinerTakip.Dtos;

namespace VeterinerTakip.Helpers;

// ModelState hatalarını API'nin ortak hata gövdesine çevirir (alan adları camelCase)
public static class ApiErrors
{
    // bodyParameters: eylemin gövdeden okunan parametre adları (ör. "input"). Gövde hiç okunamazsa MVC bu ada
    // "input alanı zorunludur" hatası ekler; kullanıcıya "body" alanında anlaşılır bir mesaj olarak gösterilir.
    public static ErrorDto FromModelState(ModelStateDictionary modelState, IReadOnlyCollection<string>? bodyParameters = null)
    {
        var errors = new Dictionary<string, string[]>();
        var hasFieldErrors = modelState.Any(e => e.Value?.Errors.Count > 0 && bodyParameters?.Contains(e.Key) != true);
        foreach (var (key, entry) in modelState)
        {
            if (entry.Errors.Count == 0)
                continue;

            if (bodyParameters?.Contains(key) == true)
            {
                // Alan hataları zaten varsa (ör. hatalı tarih) gövde hatası tekrar gösterilmez
                if (!hasFieldErrors)
                    errors["body"] = new[] { "İstek gövdesi (JSON) zorunludur veya okunamadı." };
                continue;
            }

            var field = ToFieldName(key);
            var messages = entry.Errors
                .Select(e => key == "$" ? "JSON okunamadı: biçim hatası (eksik parantez, tırnak vb.)." : ToTurkish(e))
                .Distinct()
                .ToArray();
            errors[field] = errors.TryGetValue(field, out var existing) ? existing.Concat(messages).Distinct().ToArray() : messages;
        }
        return new ErrorDto("Gönderilen veriler geçersiz.", errors);
    }

    // "$.birthDate" (JSON yolu) veya "dto.Name" / "Name" -> "birthDate" / "name"; gövdenin tamamı -> "body"
    private static string ToFieldName(string key)
    {
        if (key.StartsWith("$."))
            key = key[2..];
        else if (key == "$" || key.Length == 0)
            return "body";
        var dot = key.LastIndexOf('.');
        if (dot >= 0 && !key.Contains('['))
            key = key[(dot + 1)..];
        return key.Length == 0 ? "body" : char.ToLowerInvariant(key[0]) + key[1..];
    }

    // System.Text.Json'un İngilizce ayrıştırma hataları kullanıcıya Türkçe ve sade gösterilir
    private static string ToTurkish(ModelError error)
    {
        if (error.Exception != null || error.ErrorMessage.Contains("JSON", StringComparison.OrdinalIgnoreCase))
            return "Değer okunamadı: JSON biçimi veya alan türü hatalı.";
        if (error.ErrorMessage.Contains("non-empty request body", StringComparison.OrdinalIgnoreCase))
            return "İstek gövdesi (JSON) zorunludur.";
        return error.ErrorMessage;
    }
}

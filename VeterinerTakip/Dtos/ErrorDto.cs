using System.Text.Json.Serialization;

namespace VeterinerTakip.Dtos;

// Tüm API hatalarının ortak gövdesi: { "message": "...", "errors": { "alan": ["..."] } }
public record ErrorDto(
    string Message,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] Dictionary<string, string[]>? Errors = null);

namespace VeterinerTakip.Services;

// İsteği yapan kullanıcının kim olduğu ve neyi görebileceği. Servisler HttpContext'e değil buna bakar;
// böylece MVC (çerez), REST API ve MCP (token) aynı yetki kurallarını kullanır.
public record UserScope(string UserId, bool IsAdmin, int? VeterinarianId)
{
    public bool IsVet => VeterinarianId.HasValue;
}

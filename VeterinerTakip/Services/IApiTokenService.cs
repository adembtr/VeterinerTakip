using VeterinerTakip.Models;

namespace VeterinerTakip.Services;

// Oluşturulan anahtar: düz metin sadece bu nesnede, bir kez kullanıcıya gösterilir; veritabanında sadece özeti var
public record CreatedApiToken(ApiToken Token, string PlainText);

// REST API ve MCP için kişisel erişim anahtarları (Bearer token)
public interface IApiTokenService
{
    Task<List<ApiToken>> GetForUserAsync(string userId);
    Task<ServiceResult<CreatedApiToken>> CreateAsync(string userId, string name);
    Task<ServiceResult> RevokeAsync(string userId, int tokenId);
    // Gelen anahtarı doğrular: bilinmiyor veya iptal edilmişse null. Geçerliyse son kullanım zamanını günceller.
    Task<ApiToken?> ValidateAsync(string plainText);
}

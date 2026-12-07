using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using VeterinerTakip.Data;
using VeterinerTakip.Models;

namespace VeterinerTakip.Services;

public class ApiTokenService : IApiTokenService
{
    public const string Prefix = "vt_";
    private const int MaxActiveTokens = 10;

    private readonly ApplicationDbContext _db;

    public ApiTokenService(ApplicationDbContext db)
    {
        _db = db;
    }

    // SHA-256 özeti (64 karakter hex). Veritabanı çalınsa bile özetten anahtar geri elde edilemez.
    public static string Hash(string plainText) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(plainText))).ToLowerInvariant();

    public Task<List<ApiToken>> GetForUserAsync(string userId) =>
        _db.ApiTokens.Where(t => t.UserId == userId).OrderByDescending(t => t.CreatedAt).AsNoTracking().ToListAsync();

    public async Task<ServiceResult<CreatedApiToken>> CreateAsync(string userId, string name)
    {
        name = (name ?? "").Trim();
        if (name.Length == 0)
            return ServiceResult<CreatedApiToken>.Invalid("Anahtar adı zorunludur.", "Name");
        if (name.Length > 100)
            return ServiceResult<CreatedApiToken>.Invalid("Anahtar adı en fazla 100 karakter olabilir.", "Name");
        if (await _db.ApiTokens.CountAsync(t => t.UserId == userId && t.RevokedAt == null) >= MaxActiveTokens)
            return ServiceResult<CreatedApiToken>.Conflict($"En fazla {MaxActiveTokens} aktif anahtarınız olabilir. Önce kullanmadığınız bir anahtarı iptal edin.");

        // 32 rastgele bayt (256 bit) -> tahmin edilemez anahtar. "vt_" öneki anahtarın bu uygulamaya ait olduğunu belli eder.
        var plainText = Prefix + WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        var token = new ApiToken
        {
            UserId = userId,
            Name = name,
            TokenHash = Hash(plainText),
            CreatedAt = DateTime.Now
        };
        _db.ApiTokens.Add(token);
        await _db.SaveChangesAsync();
        return ServiceResult<CreatedApiToken>.Ok(new CreatedApiToken(token, plainText),
            "Anahtar oluşturuldu. Bu anahtarı şimdi kopyalayın; bir daha gösterilmeyecek.");
    }

    public async Task<ServiceResult> RevokeAsync(string userId, int tokenId)
    {
        // Sadece kendi anahtarı: başkasının anahtar Id'si "bulunamadı"
        var token = await _db.ApiTokens.FirstOrDefaultAsync(t => t.Id == tokenId && t.UserId == userId);
        if (token == null)
            return ServiceResult.NotFound("Anahtar bulunamadı.");
        if (token.RevokedAt != null)
            return ServiceResult.Ok("Anahtar zaten iptal edilmiş.");

        token.RevokedAt = DateTime.Now;
        await _db.SaveChangesAsync();
        return ServiceResult.Ok($"\"{token.Name}\" anahtarı iptal edildi; artık kullanılamaz.");
    }

    public async Task<ApiToken?> ValidateAsync(string plainText)
    {
        if (string.IsNullOrWhiteSpace(plainText) || !plainText.StartsWith(Prefix))
            return null;

        // Düz anahtar hiçbir yerde aranmaz: gelen anahtarın özeti, tekil indeksli TokenHash sütununda aranır
        var hash = Hash(plainText);
        var token = await _db.ApiTokens.FirstOrDefaultAsync(t => t.TokenHash == hash);
        if (token == null || token.RevokedAt != null)
            return null;

        // Her istekte veritabanına yazmamak için son kullanım en fazla dakikada bir güncellenir
        var now = DateTime.Now;
        if (token.LastUsedAt == null || now - token.LastUsedAt.Value > TimeSpan.FromMinutes(1))
        {
            token.LastUsedAt = now;
            await _db.SaveChangesAsync();
        }
        return token;
    }
}

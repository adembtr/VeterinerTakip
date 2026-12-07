namespace VeterinerTakip.Services;

public class PetPhotoStorage : IPetPhotoStorage
{
    public const long MaxBytes = 2 * 1024 * 1024; // 2 MB
    public static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp" };

    private const string Folder = "uploads/pets";
    private readonly IWebHostEnvironment _env;

    public PetPhotoStorage(IWebHostEnvironment env)
    {
        _env = env;
    }

    public async Task<ServiceResult<string>> SaveAsync(IFormFile file)
    {
        // 1) Boyut
        if (file.Length == 0)
            return ServiceResult<string>.Invalid("Fotoğraf dosyası boş.", "Photo");
        if (file.Length > MaxBytes)
            return ServiceResult<string>.Invalid("Fotoğraf en fazla 2 MB olabilir.", "Photo");

        // 2) Uzantı
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(ext))
            return ServiceResult<string>.Invalid("Sadece JPG, PNG veya WEBP fotoğraf yüklenebilir.", "Photo");

        // 3) İçerik: uzantı değiştirilmiş başka bir dosya olmasın diye dosyanın ilk baytlarına (imza) bakılır
        var header = new byte[12];
        await using (var stream = file.OpenReadStream())
        {
            var read = await stream.ReadAsync(header);
            if (read < header.Length || !IsImage(header))
                return ServiceResult<string>.Invalid("Dosya geçerli bir JPG, PNG veya WEBP resmi değil.", "Photo");
        }

        // 4) Rastgele dosya adı: kullanıcının verdiği ad kullanılmaz (çakışma ve "../" gibi saldırılar olmaz)
        var fileName = $"{Guid.NewGuid():N}{(ext == ".jpeg" ? ".jpg" : ext)}";
        var folderPath = Path.Combine(_env.WebRootPath, Folder);
        Directory.CreateDirectory(folderPath);

        await using (var target = File.Create(Path.Combine(folderPath, fileName)))
        {
            await file.CopyToAsync(target);
        }
        return ServiceResult<string>.Ok($"/{Folder}/{fileName}");
    }

    public void Delete(string? relativePath)
    {
        // Sadece kendi klasörümüzdeki dosyalar silinir
        if (string.IsNullOrEmpty(relativePath) || !relativePath.StartsWith($"/{Folder}/"))
            return;
        var fullPath = Path.Combine(_env.WebRootPath, Folder, Path.GetFileName(relativePath));
        if (File.Exists(fullPath))
            File.Delete(fullPath);
    }

    private static bool IsImage(byte[] h)
    {
        bool jpg = h[0] == 0xFF && h[1] == 0xD8 && h[2] == 0xFF;
        bool png = h[0] == 0x89 && h[1] == 0x50 && h[2] == 0x4E && h[3] == 0x47;
        bool webp = h[0] == 'R' && h[1] == 'I' && h[2] == 'F' && h[3] == 'F' && h[8] == 'W' && h[9] == 'E' && h[10] == 'B' && h[11] == 'P';
        return jpg || png || webp;
    }
}

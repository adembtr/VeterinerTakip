namespace VeterinerTakip.Services;

// Evcil hayvan fotoğraflarını wwwroot/uploads/pets altına kaydeder / siler
public interface IPetPhotoStorage
{
    // Başarılıysa Value = site içi yol (ör. "/uploads/pets/3f2a....jpg")
    Task<ServiceResult<string>> SaveAsync(IFormFile file);
    void Delete(string? relativePath);
}

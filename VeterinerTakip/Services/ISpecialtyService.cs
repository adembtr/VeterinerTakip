using VeterinerTakip.Models;

namespace VeterinerTakip.Services;

public interface ISpecialtyService
{
    Task<List<Specialty>> GetAllAsync();
    Task<Specialty?> GetByIdAsync(int id);
    Task<ServiceResult<Specialty>> CreateAsync(string name);
    Task<ServiceResult> UpdateAsync(int id, string name);
    Task<ServiceResult> DeleteAsync(int id);
}

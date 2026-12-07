using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace VeterinerTakip.Models;

// Identity kullanıcısı: Admin, Veteriner ve Üye (hayvan sahibi) aynı tabloyu kullanır, rol ile ayrılır.
public class ApplicationUser : IdentityUser
{
    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [StringLength(50, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Ad")]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [StringLength(50, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Soyad")]
    public string LastName { get; set; } = string.Empty;

    [Display(Name = "Kayıt Tarihi")]
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    // Üyenin evcil hayvanları
    public ICollection<Pet> Pets { get; set; } = new List<Pet>();

    // Kullanıcı bir veteriner hesabıysa bağlı hekim kaydı (1-1, isteğe bağlı)
    public Veterinarian? Veterinarian { get; set; }

    // MCP / API erişim anahtarları
    public ICollection<ApiToken> ApiTokens { get; set; } = new List<ApiToken>();
}

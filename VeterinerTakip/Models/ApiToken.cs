using System.ComponentModel.DataAnnotations;

namespace VeterinerTakip.Models;

// MCP / REST API için kullanıcıya ait erişim anahtarı (Bearer token).
// Anahtarın kendisi saklanmaz; yalnızca SHA-256 özeti (hex, 64 karakter) saklanır.
public class ApiToken
{
    public int Id { get; set; }

    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;

    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [StringLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Anahtar Adı")]
    public string Name { get; set; } = string.Empty;

    [StringLength(64)]
    public string TokenHash { get; set; } = string.Empty;

    [Display(Name = "Oluşturulma Tarihi")]
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    [Display(Name = "Son Kullanım")]
    public DateTime? LastUsedAt { get; set; }

    [Display(Name = "İptal Tarihi")]
    public DateTime? RevokedAt { get; set; }

    public bool IsActive => RevokedAt == null;
}

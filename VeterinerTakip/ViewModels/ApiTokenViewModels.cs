using System.ComponentModel.DataAnnotations;

namespace VeterinerTakip.ViewModels;

// Profil sayfasındaki "API / MCP anahtarlarım" bölümü
public class ApiTokensViewModel
{
    public List<ApiTokenListItem> Tokens { get; set; } = new();
    public ApiTokenCreateViewModel NewToken { get; set; } = new();

    // Yeni oluşturulan anahtarın düz metni: sadece oluşturulduktan hemen sonraki sayfada bir kez gösterilir
    public string? CreatedPlainText { get; set; }
    public string? CreatedName { get; set; }
}

public record ApiTokenListItem(int Id, string Name, DateTime CreatedAt, DateTime? LastUsedAt, DateTime? RevokedAt)
{
    public bool IsActive => RevokedAt == null;
}

public class ApiTokenCreateViewModel
{
    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [StringLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Anahtar adı")]
    public string Name { get; set; } = string.Empty;
}

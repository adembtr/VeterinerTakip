namespace VeterinerTakip.Models;

// Sistemdeki roller. [Authorize(Roles = Roles.Admin)] gibi yerlerde sabit olarak kullanılır (yazım hatası olmasın diye).
public static class Roles
{
    public const string Admin = "Admin";
    public const string Veteriner = "Veteriner";
    public const string Uye = "Uye";

    public static readonly string[] All = { Admin, Veteriner, Uye };

    public static string DisplayName(string? role) => role switch
    {
        Admin => "Yönetici",
        Veteriner => "Veteriner",
        Uye => "Üye",
        _ => "-"
    };
}

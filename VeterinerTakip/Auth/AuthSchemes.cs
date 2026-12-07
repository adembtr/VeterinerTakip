namespace VeterinerTakip.Auth;

public static class AuthSchemes
{
    // "Authorization: Bearer vt_..." başlığıyla gelen API / MCP istekleri
    public const string ApiToken = "ApiToken";

    // Varsayılan şema: başlıkta Bearer varsa ApiToken'a, yoksa Identity çerezine yönlendirir
    public const string ApiOrCookie = "ApiOrCookie";

    // Tarayıcıyı giriş sayfasına yönlendirmek yerine 401/403 dönülecek yollar
    public static bool IsApiPath(PathString path) =>
        path.StartsWithSegments("/api") || path.StartsWithSegments("/mcp");
}

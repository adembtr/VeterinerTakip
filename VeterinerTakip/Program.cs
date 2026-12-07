using System.Globalization;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerTakip.Auth;
using VeterinerTakip.Data;
using VeterinerTakip.Dtos;
using VeterinerTakip.Helpers;
using VeterinerTakip.Mcp;
using VeterinerTakip.Models;
using VeterinerTakip.Services;

var builder = WebApplication.CreateBuilder(args);

// Derleme anında üretilen statik dosyalar (ör. VeterinerTakip.styles.css) sadece Development ortamında otomatik
// bulunuyordu; "dotnet run --no-launch-profile" (Production) ile 500 hatası veriyordu. Bu satır manifest dosyası
// varsa (dotnet build/run) her ortamda kullanır; publish edilmiş uygulamada manifest olmadığı için etkisizdir.
builder.WebHost.UseStaticWebAssets();

// Veritabanı: SQLite (bağlantı dizesi appsettings.json -> ConnectionStrings:DefaultConnection)
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("'DefaultConnection' bağlantı dizesi bulunamadı.");
builder.Services.AddDbContext<ApplicationDbContext>(options => options.UseSqlite(connectionString));

// Kimlik doğrulama: ASP.NET Core Identity + roller (Admin, Veteriner, Uye)
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        // Ödevin istediği admin şifresi "sau" geçerli olsun diye şifre kuralları gevşetildi
        options.Password.RequiredLength = 3;
        options.Password.RequireDigit = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;
        options.Password.RequiredUniqueChars = 1;

        options.User.RequireUniqueEmail = true;
        options.SignIn.RequireConfirmedAccount = false;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders()
    .AddErrorDescriber<TurkishIdentityErrorDescriber>();

// Giriş çerezi: kendi hesap sayfalarımızın adresleri
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.Cookie.Name = "VeterinerTakip.Auth";
    options.Cookie.HttpOnly = true;
    options.ExpireTimeSpan = TimeSpan.FromDays(14);
    options.SlidingExpiration = true;
    // Başka siteden gelen form POST'larında çerez gönderilmez (API uçları için de CSRF koruması)
    options.Cookie.SameSite = SameSiteMode.Lax;

    // /api ve /mcp isteklerinde giriş sayfasına yönlendirme yerine 401 / 403 + JSON hata gövdesi
    options.Events.OnRedirectToLogin = context => ApiAwareRedirect(context, StatusCodes.Status401Unauthorized,
        "Bu işlem için giriş yapmanız veya API anahtarı (Bearer token) göndermeniz gerekli.");
    options.Events.OnRedirectToAccessDenied = context => ApiAwareRedirect(context, StatusCodes.Status403Forbidden,
        "Bu işlem için yetkiniz yok.");
});

// Kimlik doğrulama şemaları: tarayıcı Identity çerezi, API/MCP istemcileri "Authorization: Bearer vt_..." anahtarı.
// Varsayılan "ApiOrCookie" şeması istekte Bearer başlığı varsa ApiToken'a, yoksa çereze yönlendirir;
// böylece aynı [Authorize] kuralları ve aynı servis kapsamı iki yolda da çalışır.
builder.Services.AddAuthentication(options =>
    {
        options.DefaultScheme = AuthSchemes.ApiOrCookie;
        options.DefaultAuthenticateScheme = AuthSchemes.ApiOrCookie;
        options.DefaultChallengeScheme = AuthSchemes.ApiOrCookie;
        options.DefaultForbidScheme = AuthSchemes.ApiOrCookie;
    })
    .AddScheme<AuthenticationSchemeOptions, ApiTokenAuthenticationHandler>(AuthSchemes.ApiToken, null)
    .AddPolicyScheme(AuthSchemes.ApiOrCookie, "API anahtarı veya çerez", options =>
    {
        options.ForwardDefaultSelector = context =>
        {
            string? header = context.Request.Headers.Authorization;
            return header != null && header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
                ? AuthSchemes.ApiToken
                : IdentityConstants.ApplicationScheme;
        };
    });

// Rol değişikliği / hesap silme açık oturumlara en geç 1 dakikada yansısın (varsayılan 30 dk)
builder.Services.Configure<SecurityStampValidatorOptions>(options => options.ValidationInterval = TimeSpan.FromMinutes(1));

// Servis katmanı: tüm iş kuralları burada; MVC, REST API ve MCP aynı servisleri kullanır
builder.Services.AddScoped<IAccountService, AccountService>();
builder.Services.AddScoped<IClinicService, ClinicService>();
builder.Services.AddScoped<IServiceCatalogService, ServiceCatalogService>();
builder.Services.AddScoped<ISpecialtyService, SpecialtyService>();
builder.Services.AddScoped<IVeterinarianService, VeterinarianService>();
builder.Services.AddScoped<IUserAdminService, UserAdminService>();
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddScoped<IUserScopeService, UserScopeService>();
builder.Services.AddScoped<IPetPhotoStorage, PetPhotoStorage>();
builder.Services.AddScoped<IPetService, PetService>();
builder.Services.AddScoped<IVaccinationService, VaccinationService>();
builder.Services.AddScoped<IAppointmentService, AppointmentService>();
builder.Services.AddScoped<IApiTokenService, ApiTokenService>();
builder.Services.AddScoped<IReportService, ReportService>();

builder.Services.AddControllersWithViews(options =>
{
    // Tüm POST/PUT/DELETE isteklerinde antiforgery (CSRF) token'ı zorunlu
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());

    // Model bağlama (sayı/tarih dönüştürme) hata mesajları Türkçe; "sayı olmalı" mesajı istemci tarafında da kullanılır
    var messages = options.ModelBindingMessageProvider;
    messages.SetValueMustBeANumberAccessor(field => $"{field} alanı sayı olmalıdır.");
    messages.SetAttemptedValueIsInvalidAccessor((value, field) => $"'{value}' değeri {field} alanı için geçersiz.");
    messages.SetValueIsInvalidAccessor(value => $"'{value}' değeri geçersiz.");
    messages.SetValueMustNotBeNullAccessor(field => $"{field} alanı zorunludur.");
    messages.SetMissingBindRequiredValueAccessor(field => $"{field} alanı zorunludur.");
    messages.SetMissingKeyOrValueAccessor(() => "Değer zorunludur.");
    messages.SetNonPropertyAttemptedValueIsInvalidAccessor(value => $"'{value}' değeri geçersiz.");
    messages.SetNonPropertyValueMustBeANumberAccessor(() => "Bu alan sayı olmalıdır.");
    messages.SetUnknownValueIsInvalidAccessor(field => $"{field} alanı için girilen değer geçersiz.");

    // Mesajı verilmemiş (ve MVC'nin kendiliğinden eklediği) [Required] kuralları için Türkçe mesaj
    options.ModelMetadataDetailsProviders.Add(new TurkishValidationMetadataProvider());
})
.AddJsonOptions(options =>
{
    // API JSON'u: camelCase (varsayılan) ve durumlar sayı yerine metin ("Bekliyor", "Onaylandi")
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

// MCP sunucusu (Model Context Protocol, Streamable HTTP): yapay zekâ istemcileri /mcp adresine bağlanır.
// Durumsuz (stateless) çalışır: her JSON-RPC isteği kendi HTTP isteğinde, o isteğin kullanıcısıyla işlenir.
builder.Services.AddHttpContextAccessor();
builder.Services.AddMcpServer(options =>
    {
        options.ServerInfo = new ModelContextProtocol.Protocol.Implementation { Name = "veteriner-takip", Version = "1.0.0" };
        options.ServerInstructions = "Veteriner Kliniği Randevu ve Hasta Takip Sistemi. Araçlar API anahtarının sahibi olan kullanıcı adına " +
            "çalışır: kendi hayvanlarını, aşı takvimini ve randevularını görür, randevu talebi oluşturur veya iptal eder. " +
            "Randevu için önce 'hizmetler' ve 'uygun_saatler' araçlarıyla boş saat bulun.";
    })
    .WithHttpTransport(options => options.Stateless = true)
    .WithTools<VeterinerMcpTools>();

// [ApiController] doğrulama hataları ProblemDetails yerine ortak { message, errors } gövdesiyle 400 döner
builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.SuppressMapClientErrors = true;
    options.InvalidModelStateResponseFactory = context =>
        new BadRequestObjectResult(ApiErrors.FromModelState(context.ModelState,
            context.ActionDescriptor.Parameters
                .Where(p => p.BindingInfo?.BindingSource == Microsoft.AspNetCore.Mvc.ModelBinding.BindingSource.Body)
                .Select(p => p.Name).ToList()));
});

var app = builder.Build();

// Uygulama açılırken bekleyen migration'ları uygula, sonra roller / admin / örnek verileri ekle
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    db.Database.Migrate();
    await DbSeeder.SeedAsync(scope.ServiceProvider);
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

// Gövdesi boş hata cevapları (404, 400, 413 ...) için Türkçe hata sayfası (HomeController.StatusPage).
// REST API ve MCP kendi JSON hata gövdesini döndüğü için /api ve /mcp hariç tutulur.
app.UseWhen(context => !AuthSchemes.IsApiPath(context.Request.Path),
    branch => branch.UseStatusCodePagesWithReExecute("/Home/StatusPage", "?code={0}"));

// Türkçe kültür (tarih, gün ve para birimi gösterimi). Ondalık ayırıcı "." yapıldı:
// tarayıcıdaki jQuery doğrulaması ve sunucudaki model bağlama aynı biçimi (ör. 4.25) kabul etsin diye.
// Binlik ayırıcı boşluk: "1,5" yazılırsa sessizce 15 olarak okunmasın, hata versin.
var turkish = (CultureInfo)CultureInfo.GetCultureInfo("tr-TR").Clone();
turkish.NumberFormat.NumberDecimalSeparator = ".";
turkish.NumberFormat.NumberGroupSeparator = " ";
turkish.NumberFormat.CurrencyDecimalSeparator = ".";
turkish.NumberFormat.CurrencyGroupSeparator = " ";
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(turkish),
    SupportedCultures = new[] { turkish },
    SupportedUICultures = new[] { turkish }
});

app.UseHttpsRedirection();
// Çalışma anında yüklenen dosyalar (wwwroot/uploads/pets) için; MapStaticAssets sadece derleme anındaki dosyaları sunar
app.UseStaticFiles();
app.UseRouting();

app.UseAuthentication();
// Geçersiz / iptal edilmiş anahtar gönderilen API isteği, herkese açık uçta bile 401 alır (anonim gibi devam etmez)
app.Use(async (context, next) =>
{
    string? header = context.Request.Headers.Authorization;
    if (AuthSchemes.IsApiPath(context.Request.Path)
        && header != null && header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
        && context.User.Identity?.IsAuthenticated != true)
    {
        await context.ChallengeAsync(AuthSchemes.ApiToken);
        return;
    }
    await next();
});
app.UseAuthorization();

app.MapStaticAssets();

// Yönetim paneli (Areas/Admin): /Admin/{controller}/{action}/{id?}
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

// MCP ucu: sadece "Authorization: Bearer vt_..." API anahtarıyla (çerez kabul edilmez); anahtar yoksa / geçersizse 401
app.MapMcp("/mcp").RequireAuthorization(new AuthorizeAttribute { AuthenticationSchemes = AuthSchemes.ApiToken });

// Var olmayan API adresleri: boş sayfa yerine JSON 404
app.Map("/api/{**rest}", (HttpContext context) =>
    Results.Json(new ErrorDto("API adresi bulunamadı."), statusCode: StatusCodes.Status404NotFound));


app.Run();

// Çerez kimlik doğrulamasının yönlendirmesi: API yollarında JSON durum kodu, sayfalarda normal yönlendirme
static Task ApiAwareRedirect(RedirectContext<Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationOptions> context,
    int statusCode, string message)
{
    if (AuthSchemes.IsApiPath(context.Request.Path))
    {
        context.Response.StatusCode = statusCode;
        return context.Response.WriteAsJsonAsync(new ErrorDto(message));
    }
    context.Response.Redirect(context.RedirectUri);
    return Task.CompletedTask;
}

using System.ComponentModel;
using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using VeterinerTakip.Dtos;
using VeterinerTakip.Helpers;
using VeterinerTakip.Models;
using VeterinerTakip.Services;

namespace VeterinerTakip.Mcp;

// MCP sunucusunun araçları (/mcp, Streamable HTTP). İstek "Authorization: Bearer vt_..." anahtarıyla gelir;
// araçlar anahtarın sahibi olan kullanıcı adına çalışır ve web sitesi / REST API ile AYNI servisleri çağırır:
// kapsam (kendi hayvanları, kendi randevuları) ve randevu kuralları servislerde olduğu için burada tekrar yazılmaz.
// Sonuçlar REST API ile aynı DTO'lar olarak JSON metni döner.
[McpServerToolType]
public class VeterinerMcpTools
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        // Türkçe karakterler ş gibi kaçış dizileri yerine okunur kalsın (çıktı HTML'e yazılmıyor)
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() }
    };

    private static readonly string[] DateTimeFormats =
        { "yyyy-MM-dd HH:mm", "yyyy-MM-ddTHH:mm", "yyyy-MM-ddTHH:mm:ss", "yyyy-MM-dd HH:mm:ss", "dd.MM.yyyy HH:mm" };

    private readonly IHttpContextAccessor _http;
    private readonly IUserScopeService _scopes;
    private readonly IClinicService _clinics;
    private readonly IServiceCatalogService _services;
    private readonly IPetService _pets;
    private readonly IVaccinationService _vaccinations;
    private readonly IAppointmentService _appointments;

    public VeterinerMcpTools(IHttpContextAccessor http, IUserScopeService scopes, IClinicService clinics,
        IServiceCatalogService services, IPetService pets, IVaccinationService vaccinations, IAppointmentService appointments)
    {
        _http = http;
        _scopes = scopes;
        _clinics = clinics;
        _services = services;
        _pets = pets;
        _vaccinations = vaccinations;
        _appointments = appointments;
    }

    [McpServerTool(Name = "klinikler", Title = "Klinikler", ReadOnly = true, OpenWorld = false)]
    [Description("Sistemdeki veteriner kliniklerini listeler: id, ad, adres, telefon, aktif hizmet ve hekim sayısı. Hizmet ve randevu araçlarında klinik id'si için kullanın.")]
    public async Task<CallToolResult> Klinikler() =>
        Success((await _clinics.GetAllAsync()).Select(c => c.ToDto()));

    [McpServerTool(Name = "hizmetler", Title = "Hizmetler", ReadOnly = true, OpenWorld = false)]
    [Description("Randevu alınabilen aktif hizmetleri listeler (muayene, aşı, cerrahi vb.): id, klinik, süre (dakika) ve ücret (TL).")]
    public async Task<CallToolResult> Hizmetler(
        [Description("Sadece bu kliniğin hizmetleri (isteğe bağlı; 'klinikler' aracındaki id).")] int? klinikId = null) =>
        Success((await _services.GetAllAsync(klinikId, onlyActive: true)).Select(s => s.ToDto()));

    [McpServerTool(Name = "uygun_saatler", Title = "Uygun randevu saatleri", ReadOnly = true, OpenWorld = false)]
    [Description("Bir hizmet için seçilen gündeki boş randevu başlangıç saatlerini hekim hekim listeler (15 dakikalık aralıklarla, çalışma saatleri ve mevcut randevular dikkate alınarak).")]
    public async Task<CallToolResult> UygunSaatler(
        [Description("Hizmet id'si ('hizmetler' aracından).")] int hizmetId,
        [Description("Tarih, yyyy-MM-dd biçiminde (ör. 2026-12-15).")] string tarih,
        [Description("Klinik id'si (isteğe bağlı; verilirse hizmetin bu klinikte olduğu kontrol edilir).")] int? klinikId = null)
    {
        if (!DateOnly.TryParseExact(tarih?.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            return Error("Tarih yyyy-MM-dd biçiminde olmalıdır (ör. 2026-12-15).");
        var service = await _services.GetByIdAsync(hizmetId);
        if (service == null)
            return Error("Hizmet bulunamadı. Geçerli id'ler için 'hizmetler' aracını kullanın.");
        if (klinikId.HasValue && service.ClinicId != klinikId)
            return Error($"\"{service.Name}\" hizmeti bu klinikte verilmiyor (hizmetin kliniği: {service.Clinic.Name}, id {service.ClinicId}).");
        if (!service.IsActive)
            return Error($"\"{service.Name}\" hizmeti şu anda randevuya kapalı.");

        var slots = await _appointments.GetAvailableSlotsAsync(service.Id, date, klinikId);
        return Success(new AvailabilityResultDto(service.Id, service.Name, service.DurationMinutes, date,
            slots.Select(s => s.ToDto()).ToList()));
    }

    [McpServerTool(Name = "hayvanlarim", Title = "Hayvanlarım", ReadOnly = true, OpenWorld = false)]
    [Description("Kullanıcının evcil hayvanlarını listeler (id, ad, tür, ırk, yaş, kilo). Hekim hesabında randevusu olan hastalar, yöneticide tüm hayvanlar listelenir.")]
    public async Task<CallToolResult> Hayvanlarim() =>
        Success((await _pets.GetListAsync(await ScopeAsync())).Select(p => p.ToDto()));

    [McpServerTool(Name = "asi_takvimi", Title = "Aşı takvimi", ReadOnly = true, OpenWorld = false)]
    [Description("Bir evcil hayvanın aşı geçmişini ve yaklaşan / gecikmiş tekrar dozlarını (durumlarıyla) gösterir.")]
    public async Task<CallToolResult> AsiTakvimi(
        [Description("Hayvanın adı (ör. Pamuk) veya id'si. Aynı adda birden fazla hayvan varsa id ile tekrar sorun.")] string hayvanAdi)
    {
        var scope = await ScopeAsync();
        var (pet, problem) = await FindPetAsync(scope, hayvanAdi);
        if (pet == null)
            return problem!;

        var items = await _vaccinations.GetForPetAsync(scope, pet.Id);
        return items == null
            ? Error("Evcil hayvan bulunamadı.")
            : Success(DtoMapper.ToVaccinationsDto(pet.Id, pet.Name, items));
    }

    [McpServerTool(Name = "randevularim", Title = "Randevularım", ReadOnly = true, OpenWorld = false)]
    [Description("Kullanıcının randevularını listeler (hayvan, hizmet, hekim, klinik, tarih-saat, durum, ücret). Hekim hesabında kendisine alınan randevular listelenir.")]
    public async Task<CallToolResult> Randevularim(
        [Description("Durum filtresi (isteğe bağlı): Bekliyor, Onaylandı, Reddedildi, Tamamlandı veya İptal.")] string? durum = null)
    {
        AppointmentStatus? status = null;
        if (!string.IsNullOrWhiteSpace(durum))
        {
            status = ParseStatus(durum);
            if (status == null)
                return Error("Geçersiz durum. Geçerli değerler: Bekliyor, Onaylandı, Reddedildi, Tamamlandı, İptal.");
        }

        var scope = await ScopeAsync();
        var list = await _appointments.GetListAsync(scope, new AppointmentFilter { Status = status });
        return Success(list.Select(a => a.ToDto(_appointments.GetPermissions(scope, a))));
    }

    [McpServerTool(Name = "randevu_olustur", Title = "Randevu oluştur", ReadOnly = false, Destructive = false,
        Idempotent = false, OpenWorld = false)]
    [Description("Evcil hayvan için randevu talebi oluşturur (durum: Bekliyor, hekim onaylayınca kesinleşir). Saat uygun değilse nedenini ve aynı hekimin en yakın boş saatlerini döndürür. Önce 'uygun_saatler' ile boş saatleri kontrol edin.")]
    public async Task<CallToolResult> RandevuOlustur(
        [Description("Hayvanın adı veya id'si ('hayvanlarim' aracından).")] string hayvanAdi,
        [Description("Hizmet id'si ('hizmetler' aracından).")] int hizmetId,
        [Description("Veteriner hekim id'si ('uygun_saatler' sonucundaki veterinarianId).")] int veterinerId,
        [Description("Randevu başlangıcı, yerel saat: yyyy-MM-dd HH:mm (ör. 2026-12-15 10:30). Dakika 00, 15, 30 veya 45 olmalı.")] string tarihSaat,
        [Description("Hekime not (isteğe bağlı, en fazla 500 karakter), ör. şikayet.")] string? not = null)
    {
        var user = _http.HttpContext?.User;
        if (user == null || !(user.IsInRole(Roles.Uye) || user.IsInRole(Roles.Admin)))
            return Error("Randevu sadece üye (hayvan sahibi) veya yönetici hesabıyla oluşturulabilir.");
        if (!DateTime.TryParseExact(tarihSaat?.Trim(), DateTimeFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var start))
            return Error("tarihSaat yyyy-MM-dd HH:mm biçiminde olmalıdır (ör. 2026-12-15 10:30).");
        if (not != null && not.Length > 500)
            return Error("Not en fazla 500 karakter olabilir.");

        var scope = await ScopeAsync();
        var (pet, problem) = await FindPetAsync(scope, hayvanAdi);
        if (pet == null)
            return problem!;

        var service = await _services.GetByIdAsync(hizmetId);
        if (service == null)
            return Error("Hizmet bulunamadı. Geçerli id'ler için 'hizmetler' aracını kullanın.");

        // Bütün kurallar (çalışma saati, hekim müsaitliği, çakışma, geçmiş tarih...) randevu formundakiyle aynı servis metodunda
        var result = await _appointments.BookAsync(scope,
            new BookingRequest(pet.Id, service.ClinicId, service.Id, veterinerId, start, string.IsNullOrWhiteSpace(not) ? null : not.Trim()));
        if (!result.Succeeded)
        {
            var nearby = await NearbySlotsAsync(service.Id, veterinerId, pet.Id, start);
            return Error(result.Message ?? "Randevu oluşturulamadı.", new
            {
                neden = result.Message,
                yakinBosSaatler = nearby,
                ipucu = nearby.Count > 0
                    ? "Bu saatlerden biriyle tekrar deneyebilirsiniz."
                    : "Yakın günlerde bu hekimde boş saat bulunamadı; başka hekim için 'uygun_saatler' aracını kullanın."
            });
        }

        var created = (await _appointments.GetDetailsAsync(scope, result.Value!.Id))!;
        return Success(new
        {
            mesaj = "Randevu talebiniz alındı. Durum: Bekliyor (hekim onayı bekleniyor).",
            randevu = created.ToDto(_appointments.GetPermissions(scope, created))
        });
    }

    [McpServerTool(Name = "randevu_iptal", Title = "Randevu iptal", ReadOnly = false, Destructive = true,
        Idempotent = true, OpenWorld = false)]
    [Description("Kullanıcının bekleyen veya onaylanmış (henüz başlamamış) randevusunu iptal eder.")]
    public async Task<CallToolResult> RandevuIptal(
        [Description("İptal edilecek randevunun id'si ('randevularim' aracından).")] int randevuId)
    {
        var scope = await ScopeAsync();
        var result = await _appointments.CancelAsync(scope, randevuId);
        if (!result.Succeeded)
            return Error(result.Message ?? "Randevu iptal edilemedi.");

        var a = (await _appointments.GetDetailsAsync(scope, randevuId))!;
        return Success(new { mesaj = result.Message ?? "Randevu iptal edildi.", randevu = a.ToDto(_appointments.GetPermissions(scope, a)) });
    }

    // ---------------- yardımcılar ----------------

    // /mcp ucu RequireAuthorization ile korunduğu için burada her zaman doğrulanmış bir kullanıcı vardır
    private async Task<UserScope> ScopeAsync()
    {
        var user = _http.HttpContext?.User;
        if (user?.Identity?.IsAuthenticated != true)
            throw new ModelContextProtocol.McpException("Kimlik doğrulanamadı.");
        return await _scopes.ForPrincipalAsync(user);
    }

    // Hayvanı adından (veya id'sinden) bulur; sadece kullanıcının görebildiği hayvanlar arasında arar
    private async Task<(Pet? Pet, CallToolResult? Problem)> FindPetAsync(UserScope scope, string? nameOrId)
    {
        var text = (nameOrId ?? "").Trim().TrimStart('#');
        if (text.Length == 0)
            return (null, Error("Hayvan adı zorunludur."));

        var visible = await _pets.GetListAsync(scope);
        if (int.TryParse(text, out var id))
        {
            var byId = visible.FirstOrDefault(p => p.Id == id);
            return byId != null ? (byId, null) : (null, Error("Bu id ile evcil hayvanınız bulunamadı."));
        }

        var turkish = CultureInfo.GetCultureInfo("tr-TR");
        var matches = visible.Where(p => string.Compare(p.Name, text, turkish, CompareOptions.IgnoreCase) == 0).ToList();
        if (matches.Count == 0)
            matches = visible.Where(p => turkish.CompareInfo.IndexOf(p.Name, text, CompareOptions.IgnoreCase) >= 0).ToList();

        if (matches.Count == 1)
            return (matches[0], null);
        if (matches.Count == 0)
            return (null, Error($"\"{text}\" adında evcil hayvanınız bulunamadı.",
                new { hayvanlariniz = visible.Select(p => new { p.Id, p.Name, p.Species }) }));

        return (null, Error($"\"{text}\" adıyla birden fazla hayvan bulundu. Lütfen hangisi olduğunu id ile belirtin (hayvanAdi olarak id yazın).",
            new { adaylar = matches.Select(p => new { p.Id, p.Name, p.Species, p.Breed, Sahibi = $"{p.Owner?.FirstName} {p.Owner?.LastName}".Trim() }) }));
    }

    // Çakışmada öneri: aynı hekimin o günkü en yakın boş saatleri; o gün yoksa sonraki 7 günün ilk boş saatleri
    // Geçmiş bir saat istendiyse arama bugünden (şu andan) başlar
    private async Task<List<string>> NearbySlotsAsync(int serviceId, int vetId, int petId, DateTime requested)
    {
        if (requested < DateTime.Now)
            requested = DateTime.Now;
        var day = DateOnly.FromDateTime(requested);
        var sameDay = (await _appointments.GetAvailableSlotsAsync(serviceId, day, vetId: vetId, petId: petId))
            .SelectMany(v => v.Times.Select(t => day.ToDateTime(t)))
            .Where(t => t > DateTime.Now)
            .OrderBy(t => Math.Abs((t - requested).TotalMinutes))
            .Take(6).OrderBy(t => t)
            .ToList();
        if (sameDay.Count > 0)
            return sameDay.Select(t => t.ToString("yyyy-MM-dd HH:mm")).ToList();

        for (var i = 1; i <= 7; i++)
        {
            var next = day.AddDays(i);
            var times = (await _appointments.GetAvailableSlotsAsync(serviceId, next, vetId: vetId, petId: petId))
                .SelectMany(v => v.Times).OrderBy(t => t).Take(6).ToList();
            if (times.Count > 0)
                return times.Select(t => next.ToDateTime(t).ToString("yyyy-MM-dd HH:mm")).ToList();
        }
        return new List<string>();
    }

    // "onaylandı", "IPTAL", "tamamlandi" ... -> enum (Türkçe karakterler ve büyük/küçük harf fark etmez)
    private static AppointmentStatus? ParseStatus(string text)
    {
        static string Normalize(string s) => s.Trim().ToLower(CultureInfo.GetCultureInfo("tr-TR"))
            .Replace('ı', 'i').Replace('ş', 's').Replace('ğ', 'g').Replace('ü', 'u').Replace('ö', 'o').Replace('ç', 'c');
        var wanted = Normalize(text);
        foreach (var status in Enum.GetValues<AppointmentStatus>())
        {
            if (Normalize(status.ToString()) == wanted || Normalize(DisplayHelpers.StatusText(status)) == wanted)
                return status;
        }
        return null;
    }

    private static CallToolResult Success(object value) => new()
    {
        Content = [new TextContentBlock { Text = JsonSerializer.Serialize(value, Json) }]
    };

    // Hata da okunur JSON: { hata: "...", ...ek bilgi }
    private static CallToolResult Error(string message, object? details = null) => new()
    {
        IsError = true,
        Content = [new TextContentBlock
        {
            Text = details == null
                ? JsonSerializer.Serialize(new { hata = message }, Json)
                : JsonSerializer.Serialize(new { hata = message, ayrinti = details }, Json)
        }]
    };
}

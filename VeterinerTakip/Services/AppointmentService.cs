using Microsoft.EntityFrameworkCore;
using VeterinerTakip.Data;
using VeterinerTakip.Helpers;
using VeterinerTakip.Models;

namespace VeterinerTakip.Services;

public class AppointmentService : IAppointmentService
{
    public const int SlotMinutes = 15;

    // Çakışma hesabına giren durumlar: iptal / red edilen ve tamamlanan randevular saati meşgul etmez
    private static readonly AppointmentStatus[] ActiveStatuses = { AppointmentStatus.Bekliyor, AppointmentStatus.Onaylandi };

    private readonly ApplicationDbContext _db;

    public AppointmentService(ApplicationDbContext db)
    {
        _db = db;
    }

    // ================= Yetki (IDOR koruması) =================

    // Üye: kendi hayvanlarının randevuları; veteriner: kendisine alınanlar (+ varsa kendi hayvanlarınınkiler); admin: hepsi
    public static IQueryable<Appointment> Visible(IQueryable<Appointment> query, UserScope scope)
    {
        if (scope.IsAdmin)
            return query;
        if (scope.IsVet)
            return query.Where(a => a.VeterinarianId == scope.VeterinarianId || a.Pet.OwnerId == scope.UserId);
        return query.Where(a => a.Pet.OwnerId == scope.UserId);
    }

    public AppointmentPermissions GetPermissions(UserScope scope, Appointment a)
    {
        var now = DateTime.Now;
        bool isOwner = a.Pet.OwnerId == scope.UserId;
        bool isOwnVetOrAdmin = scope.IsAdmin || (scope.IsVet && a.VeterinarianId == scope.VeterinarianId);
        bool activeFuture = ActiveStatuses.Contains(a.Status) && a.StartTime > now;

        return new AppointmentPermissions(
            CanEdit: isOwner && activeFuture,
            CanCancel: (isOwner || scope.IsAdmin) && activeFuture,
            CanApprove: isOwnVetOrAdmin && a.Status == AppointmentStatus.Bekliyor && a.StartTime > now,
            CanReject: isOwnVetOrAdmin && a.Status == AppointmentStatus.Bekliyor,
            CanWriteNote: isOwnVetOrAdmin &&
                          ((a.Status == AppointmentStatus.Onaylandi && a.StartTime <= now) || a.Status == AppointmentStatus.Tamamlandi),
            CanDelete: scope.IsAdmin,
            // Hayvan sayfası PetService.Visible kuralıyla aynı: veteriner iptal / red edilmiş randevudan hayvana erişemez
            CanViewPet: isOwner || scope.IsAdmin ||
                        (scope.IsVet && a.VeterinarianId == scope.VeterinarianId && PetService.VetCareStatuses.Contains(a.Status)));
    }

    // ================= Listeleme =================

    public async Task<List<Appointment>> GetListAsync(UserScope scope, AppointmentFilter? filter = null)
    {
        var query = ApplyFilter(WithListIncludes(Visible(_db.Appointments, scope)), filter ?? new AppointmentFilter());
        return await query.OrderByDescending(a => a.StartTime).ToListAsync();
    }

    // Haftanın Pazartesi'si: geçerli bir yyyy-MM-dd verilirse o günün haftası, aksi halde bugünün haftası
    public static DateOnly ResolveWeekStart(string? week, DateOnly today)
    {
        var date = today;
        if (DateOnly.TryParseExact(week?.Trim(), "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out var parsed) && parsed.Year is >= 2000 and <= 2100)
            date = parsed;
        return date.AddDays(-(((int)date.DayOfWeek + 6) % 7));
    }

    public async Task<VetWeek?> GetVetWeekAsync(UserScope scope, string? week, DateOnly? today = null)
    {
        if (!scope.IsVet)
            return null;
        var vetId = scope.VeterinarianId!.Value;
        var vet = await _db.Veterinarians.AsNoTracking().Include(v => v.Clinic).FirstOrDefaultAsync(v => v.Id == vetId);
        if (vet == null)
            return null;

        var weekStart = ResolveWeekStart(week, today ?? DateOnly.FromDateTime(DateTime.Today));
        var from = weekStart.ToDateTime(TimeOnly.MinValue);
        var to = weekStart.AddDays(7).ToDateTime(TimeOnly.MinValue);   // sonraki Pazartesi 00:00 (dahil değil)
        var shown = new[] { AppointmentStatus.Bekliyor, AppointmentStatus.Onaylandi, AppointmentStatus.Tamamlandi };

        // Sadece bu hekime alınan randevular: kendi hayvanlarının (başka hekimdeki) randevuları Visible'a girse de burada elenir
        var appointments = await Visible(_db.Appointments, scope)
            .Where(a => a.VeterinarianId == vetId && a.StartTime >= from && a.StartTime < to && shown.Contains(a.Status))
            .Include(a => a.Pet)
            .Include(a => a.Service)
            .AsNoTracking()
            .OrderBy(a => a.StartTime).ThenBy(a => a.Id)
            .ToListAsync();
        var hours = await _db.ClinicWorkingHours.AsNoTracking().Where(h => h.ClinicId == vet.ClinicId).ToListAsync();

        return new VetWeek(weekStart, vet.FullName, vet.Clinic.Name, hours, appointments);
    }

    public async Task<PagedResult<Appointment>> GetPagedAsync(UserScope scope, AppointmentFilter? filter, string? sort,
        string? dir, int? page, int pageSize = PagedResult<Appointment>.DefaultPageSize)
    {
        var query = ApplyFilter(WithListIncludes(Visible(_db.Appointments, scope)), filter ?? new AppointmentFilter());

        // Sıralama anahtarı beyaz listeden gelir; tarih varsayılan olarak yeniden eskiye
        var key = ListPaging.ResolveSort(sort, AppointmentSortKeys.All, AppointmentSortKeys.Date);
        var descending = ListPaging.ResolveDescending(dir, defaultDescending: key == AppointmentSortKeys.Date);
        var ordered = OrderBy(query, key, descending);

        var total = await query.CountAsync();
        var current = ListPaging.ClampPage(page, total, pageSize);
        var items = await ordered.Skip((current - 1) * pageSize).Take(pageSize).ToListAsync();
        return new PagedResult<Appointment>(items, current, pageSize, total, key, descending);
    }

    private static IQueryable<Appointment> WithListIncludes(IQueryable<Appointment> query) =>
        query
            .Include(a => a.Pet).ThenInclude(p => p.Owner)
            .Include(a => a.Veterinarian)
            .Include(a => a.Service)
            .Include(a => a.Clinic)
            .Include(a => a.ExaminationNote)
            .AsSplitQuery()
            .AsNoTracking();

    private static IQueryable<Appointment> ApplyFilter(IQueryable<Appointment> query, AppointmentFilter filter)
    {
        if (filter.Status.HasValue)
            query = query.Where(a => a.Status == filter.Status.Value);
        if (filter.From.HasValue)
        {
            var from = filter.From.Value.ToDateTime(TimeOnly.MinValue);
            query = query.Where(a => a.StartTime >= from);
        }
        if (filter.To.HasValue)
        {
            var toExclusive = filter.To.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
            query = query.Where(a => a.StartTime < toExclusive);
        }
        if (filter.ClinicId.HasValue)
            query = query.Where(a => a.ClinicId == filter.ClinicId.Value);
        if (filter.VeterinarianId.HasValue)
            query = query.Where(a => a.VeterinarianId == filter.VeterinarianId.Value);
        if (filter.PetId.HasValue)
            query = query.Where(a => a.PetId == filter.PetId.Value);
        if (filter.UpcomingOnly)
        {
            var now = DateTime.Now;
            query = query.Where(a => a.StartTime > now);
        }
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var pattern = $"%{filter.Search.Trim()}%";
            query = query.Where(a => EF.Functions.Like(a.Pet.Name, pattern)
                                     || EF.Functions.Like(a.Pet.Owner.FirstName + " " + a.Pet.Owner.LastName, pattern)
                                     || EF.Functions.Like(a.Pet.Owner.Email!, pattern));
        }
        return query;
    }

    // Her sıralamanın sonuna Id eklenir: eşit değerlerde sayfalar arasında kayıt tekrarlanmaz / kaybolmaz
    private static IQueryable<Appointment> OrderBy(IQueryable<Appointment> query, string key, bool descending)
    {
        IOrderedQueryable<Appointment> ordered = key switch
        {
            AppointmentSortKeys.Status => Order(query, a => a.Status == AppointmentStatus.Bekliyor ? 0
                : a.Status == AppointmentStatus.Onaylandi ? 1
                : a.Status == AppointmentStatus.Tamamlandi ? 2
                : a.Status == AppointmentStatus.Reddedildi ? 3 : 4, descending),
            AppointmentSortKeys.Vet => Then(Order(query, a => a.Veterinarian.FirstName, descending),
                a => a.Veterinarian.LastName, descending),
            AppointmentSortKeys.Member => Then(Order(query, a => a.Pet.Owner.FirstName, descending),
                a => a.Pet.Owner.LastName, descending),
            AppointmentSortKeys.Pet => Order(query, a => a.Pet.Name, descending),
            _ => Order(query, a => a.StartTime, descending)
        };
        return ordered.ThenBy(a => a.Id);
    }

    private static IOrderedQueryable<Appointment> Then<TKey>(IOrderedQueryable<Appointment> query,
        System.Linq.Expressions.Expression<Func<Appointment, TKey>> key, bool descending) =>
        descending ? query.ThenByDescending(key) : query.ThenBy(key);

    private static IOrderedQueryable<Appointment> Order<TKey>(IQueryable<Appointment> query,
        System.Linq.Expressions.Expression<Func<Appointment, TKey>> key, bool descending) =>
        descending ? query.OrderByDescending(key) : query.OrderBy(key);

    public Task<Appointment?> GetDetailsAsync(UserScope scope, int id) =>
        Visible(_db.Appointments, scope)
            .Include(a => a.Pet).ThenInclude(p => p.Owner)
            .Include(a => a.Veterinarian)
            .Include(a => a.Service)
            .Include(a => a.Clinic)
            .Include(a => a.ExaminationNote)
            .AsSplitQuery()
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == id);

    // ================= Randevu alma =================

    public async Task<ServiceResult<Appointment>> BookAsync(UserScope scope, BookingRequest request)
    {
        // Kontrol + kayıt aynı transaction içinde: SQLite'ta yazma kilidi alınır, iki kişi aynı saati aynı anda alamaz
        await using var transaction = await _db.Database.BeginTransactionAsync();

        var check = await CheckBookingAsync(scope, request, excludeAppointmentId: null);
        if (!check.Succeeded)
            return ServiceResult<Appointment>.From(check);
        var ctx = check.Value!;

        var appointment = new Appointment
        {
            PetId = request.PetId,
            VeterinarianId = request.VeterinarianId,
            ServiceId = request.ServiceId,
            ClinicId = request.ClinicId,
            StartTime = request.Start,
            EndTime = request.Start.AddMinutes(ctx.Service.DurationMinutes),
            // Süre ve ücret randevu anında hizmetten kopyalanır
            DurationMinutes = ctx.Service.DurationMinutes,
            Price = ctx.Service.Price,
            Status = AppointmentStatus.Bekliyor,
            OwnerNote = Clean(request.OwnerNote),
            CreatedAt = DateTime.Now
        };
        _db.Appointments.Add(appointment);
        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        return ServiceResult<Appointment>.Ok(appointment,
            $"Randevu talebiniz alındı ({request.Start:dd.MM.yyyy HH:mm}). Hekim onayladığında durumu \"Onaylandı\" olacak.");
    }

    public async Task<ServiceResult> UpdateAsync(UserScope scope, int id, BookingRequest request)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync();

        var appointment = await Visible(_db.Appointments, scope).Include(a => a.Pet).FirstOrDefaultAsync(a => a.Id == id);
        if (appointment == null)
            return ServiceResult.NotFound("Randevu bulunamadı.");
        if (!CanChangeBooking(scope, appointment))
            return ServiceResult.Forbidden("Randevuyu sadece hayvan sahibi değiştirebilir.");
        if (!ActiveStatuses.Contains(appointment.Status))
            return ServiceResult.Conflict("Sadece bekleyen veya onaylanmış randevular değiştirilebilir.");
        if (appointment.StartTime <= DateTime.Now)
            return ServiceResult.Conflict("Saati geçmiş randevu değiştirilemez.");

        // Aynı kurallar yeniden kontrol edilir; randevunun kendisi çakışma hesabına katılmaz
        var check = await CheckBookingAsync(scope, request, excludeAppointmentId: id);
        if (!check.Succeeded)
            return check;
        var ctx = check.Value!;

        appointment.PetId = request.PetId;
        appointment.ClinicId = request.ClinicId;
        appointment.ServiceId = request.ServiceId;
        appointment.VeterinarianId = request.VeterinarianId;
        appointment.StartTime = request.Start;
        appointment.EndTime = request.Start.AddMinutes(ctx.Service.DurationMinutes);
        appointment.DurationMinutes = ctx.Service.DurationMinutes;
        appointment.Price = ctx.Service.Price;
        appointment.OwnerNote = Clean(request.OwnerNote);
        // Değişen randevu hekim tarafından yeniden onaylanmalı
        appointment.Status = AppointmentStatus.Bekliyor;
        appointment.RejectReason = null;

        await _db.SaveChangesAsync();
        await transaction.CommitAsync();
        return ServiceResult.Ok("Randevu güncellendi ve yeniden onaya gönderildi.");
    }

    // ================= Durum değişiklikleri =================

    public async Task<ServiceResult> CancelAsync(UserScope scope, int id)
    {
        var a = await LoadForActionAsync(scope, id);
        if (a == null)
            return ServiceResult.NotFound("Randevu bulunamadı.");
        if (a.Pet.OwnerId != scope.UserId && !scope.IsAdmin)
            return ServiceResult.Forbidden("Randevuyu sadece hayvan sahibi iptal edebilir.");
        if (!ActiveStatuses.Contains(a.Status))
            return ServiceResult.Conflict("Sadece bekleyen veya onaylanmış randevular iptal edilebilir.");
        if (a.StartTime <= DateTime.Now)
            return ServiceResult.Conflict("Başlama saati geçmiş randevu iptal edilemez.");

        a.Status = AppointmentStatus.Iptal;
        await _db.SaveChangesAsync();
        return ServiceResult.Ok("Randevu iptal edildi.");
    }

    public async Task<ServiceResult> ApproveAsync(UserScope scope, int id)
    {
        var a = await LoadForActionAsync(scope, id);
        if (a == null)
            return ServiceResult.NotFound("Randevu bulunamadı.");
        if (!IsOwnVetOrAdmin(scope, a))
            return ServiceResult.Forbidden("Randevuyu sadece ilgili veteriner veya admin onaylayabilir.");
        if (a.Status != AppointmentStatus.Bekliyor)
            return ServiceResult.Conflict("Sadece \"Bekliyor\" durumundaki randevular onaylanabilir.");
        if (a.StartTime <= DateTime.Now)
            return ServiceResult.Conflict("Saati geçmiş randevu onaylanamaz; reddedebilirsiniz.");

        a.Status = AppointmentStatus.Onaylandi;
        await _db.SaveChangesAsync();
        return ServiceResult.Ok($"{a.Pet.Name} için {a.StartTime:dd.MM.yyyy HH:mm} randevusu onaylandı.");
    }

    public async Task<ServiceResult> RejectAsync(UserScope scope, int id, string reason)
    {
        var a = await LoadForActionAsync(scope, id);
        if (a == null)
            return ServiceResult.NotFound("Randevu bulunamadı.");
        if (!IsOwnVetOrAdmin(scope, a))
            return ServiceResult.Forbidden("Randevuyu sadece ilgili veteriner veya admin reddedebilir.");
        if (a.Status != AppointmentStatus.Bekliyor)
            return ServiceResult.Conflict("Sadece \"Bekliyor\" durumundaki randevular reddedilebilir.");
        if (string.IsNullOrWhiteSpace(reason))
            return ServiceResult.Invalid("Red nedeni zorunludur.", "Reason");
        if (reason.Trim().Length > 500)
            return ServiceResult.Invalid("Red nedeni en fazla 500 karakter olabilir.", "Reason");

        a.Status = AppointmentStatus.Reddedildi;
        a.RejectReason = reason.Trim();
        await _db.SaveChangesAsync();
        return ServiceResult.Ok($"{a.Pet.Name} için {a.StartTime:dd.MM.yyyy HH:mm} randevusu reddedildi.");
    }

    public async Task<ServiceResult> SaveExamNoteAsync(UserScope scope, int appointmentId, ExaminationNote note)
    {
        var a = await Visible(_db.Appointments, scope)
            .Include(x => x.Pet)
            .Include(x => x.ExaminationNote)
            .FirstOrDefaultAsync(x => x.Id == appointmentId);
        if (a == null)
            return ServiceResult.NotFound("Randevu bulunamadı.");
        if (!IsOwnVetOrAdmin(scope, a))
            return ServiceResult.Forbidden("Muayene notunu sadece randevunun veterineri veya admin girebilir.");

        bool firstNote = a.Status == AppointmentStatus.Onaylandi;
        if (firstNote && a.StartTime > DateTime.Now)
            return ServiceResult.Conflict("Muayene notu randevu saati geldikten sonra girilebilir.");
        if (!firstNote && a.Status != AppointmentStatus.Tamamlandi)
            return ServiceResult.Conflict("Muayene notu sadece onaylanmış (veya tamamlanmış) randevulara girilebilir.");
        if (string.IsNullOrWhiteSpace(note.Diagnosis))
            return ServiceResult.Invalid("Teşhis alanı zorunludur.", nameof(ExaminationNote.Diagnosis));

        if (a.ExaminationNote == null)
        {
            a.ExaminationNote = new ExaminationNote { CreatedAt = DateTime.Now };
        }
        a.ExaminationNote.Diagnosis = note.Diagnosis.Trim();
        a.ExaminationNote.Treatment = Clean(note.Treatment);
        a.ExaminationNote.Notes = Clean(note.Notes);
        a.ExaminationNote.MeasuredWeightKg = note.MeasuredWeightKg;

        // Muayenede ölçülen kilo hayvanın güncel kilosu olur
        if (note.MeasuredWeightKg.HasValue)
            a.Pet.WeightKg = note.MeasuredWeightKg.Value;

        a.Status = AppointmentStatus.Tamamlandi;
        await _db.SaveChangesAsync();
        return ServiceResult.Ok(firstNote ? "Muayene notu kaydedildi, randevu tamamlandı." : "Muayene notu güncellendi.");
    }

    public async Task<ServiceResult> DeleteAsync(UserScope scope, int id)
    {
        var a = await LoadForActionAsync(scope, id);
        if (a == null)
            return ServiceResult.NotFound("Randevu bulunamadı.");
        if (!scope.IsAdmin)
            return ServiceResult.Forbidden("Randevuları sadece admin silebilir.");

        _db.Appointments.Remove(a); // muayene notu Cascade ile silinir
        await _db.SaveChangesAsync();
        return ServiceResult.Ok("Randevu silindi.");
    }

    // ================= Boş saatler =================

    public async Task<List<VetSlots>> GetAvailableSlotsAsync(int serviceId, DateOnly date, int? clinicId = null, int? vetId = null,
        int? petId = null, int? excludeAppointmentId = null)
    {
        var result = new List<VetSlots>();
        var service = await _db.Services.Include(s => s.Clinic).AsNoTracking().FirstOrDefaultAsync(s => s.Id == serviceId);
        if (service == null || !service.IsActive || (clinicId.HasValue && service.ClinicId != clinicId))
            return result;

        // Bu hizmeti veren hekimler (hizmet kliniğe ait olduğu için hekimler de o klinikte)
        var vetIds = await _db.Veterinarians
            .Where(v => v.ClinicId == service.ClinicId && v.Services.Any(s => s.Id == serviceId))
            .Where(v => vetId == null || v.Id == vetId)
            .OrderBy(v => v.FirstName)
            .Select(v => v.Id)
            .ToListAsync();

        foreach (var id in vetIds)
        {
            var ctx = await LoadContextAsync(service, id, date, petId, excludeAppointmentId);
            var times = new SortedSet<TimeOnly>();
            foreach (var range in ctx.VetRanges)
            {
                // Aralığın başlangıcını 15 dakikalık ızgaraya yuvarla (ör. 09:10 -> 09:15)
                int minutes = range.Start.Hour * 60 + range.Start.Minute;
                minutes = (minutes + SlotMinutes - 1) / SlotMinutes * SlotMinutes;
                for (; minutes + service.DurationMinutes <= range.End.Hour * 60 + range.End.Minute; minutes += SlotMinutes)
                {
                    var start = date.ToDateTime(new TimeOnly(minutes / 60, minutes % 60));
                    if (CheckTime(ctx, start) == null) // randevu alırken kullanılan kontrolün aynısı
                        times.Add(TimeOnly.FromDateTime(start));
                }
            }
            result.Add(new VetSlots(id, ctx.Vet.FullName, service.ClinicId, service.Clinic.Name, times.ToList()));
        }
        return result;
    }

    // ================= Kurallar =================

    // Bir günün kontrolü için gereken her şey tek seferde yüklenir
    private sealed class BookingContext
    {
        public Service Service { get; init; } = null!;
        public Veterinarian Vet { get; init; } = null!;
        public string PetName { get; init; } = "";
        public ClinicWorkingHour? ClinicHours { get; init; }
        public List<VetAvailability> VetSlotsOfDay { get; init; } = new();
        public List<(TimeOnly Start, TimeOnly End)> VetRanges { get; init; } = new();
        public List<Appointment> VetBusy { get; init; } = new();
        public List<Appointment> PetBusy { get; init; } = new();
    }

    private async Task<BookingContext> LoadContextAsync(Service service, int vetId, DateOnly date, int? petId, int? excludeId)
    {
        var dayStart = date.ToDateTime(TimeOnly.MinValue);
        var dayEnd = dayStart.AddDays(1);

        var vet = await _db.Veterinarians.Include(v => v.Availabilities).AsNoTracking().FirstAsync(v => v.Id == vetId);

        // O gün hekimi / hayvanı meşgul eden aktif randevular (Bekliyor + Onaylandı)
        var busy = _db.Appointments.AsNoTracking()
            .Where(a => ActiveStatuses.Contains(a.Status) && a.StartTime < dayEnd && a.EndTime > dayStart && a.Id != excludeId);

        return new BookingContext
        {
            Service = service,
            Vet = vet,
            PetName = petId == null ? "" : await _db.Pets.Where(p => p.Id == petId).Select(p => p.Name).FirstOrDefaultAsync() ?? "",
            ClinicHours = await _db.ClinicWorkingHours.AsNoTracking()
                .FirstOrDefaultAsync(w => w.ClinicId == service.ClinicId && w.DayOfWeek == date.DayOfWeek),
            VetSlotsOfDay = vet.Availabilities.Where(a => a.DayOfWeek == date.DayOfWeek).OrderBy(a => a.StartTime).ToList(),
            VetRanges = MergeRanges(vet.Availabilities.Where(a => a.DayOfWeek == date.DayOfWeek)),
            VetBusy = await busy.Where(a => a.VeterinarianId == vetId).ToListAsync(),
            PetBusy = petId == null ? new List<Appointment>() : await busy.Where(a => a.PetId == petId).ToListAsync()
        };
    }

    // Seçilen kayıtların (hayvan, klinik, hizmet, hekim) uygunluğu + saat kontrolü. Başarılıysa yüklenen bağlamı döner.
    private async Task<ServiceResult<BookingContext>> CheckBookingAsync(UserScope scope, BookingRequest r, int? excludeAppointmentId)
    {
        // Hayvan: kullanıcının kendi hayvanı olmalı (admin herkes adına alabilir). Başkasının hayvanı "bulunamadı".
        var pet = await _db.Pets.AsNoTracking().FirstOrDefaultAsync(p => p.Id == r.PetId);
        if (pet == null || (!scope.IsAdmin && pet.OwnerId != scope.UserId))
            return new ServiceResult<BookingContext>
                { Status = ResultStatus.NotFound, Message = "Evcil hayvan bulunamadı.", Field = "PetId" };

        if (!await _db.Clinics.AnyAsync(c => c.Id == r.ClinicId))
            return ServiceResult<BookingContext>.Invalid("Klinik bulunamadı.", "ClinicId");

        var service = await _db.Services.AsNoTracking().FirstOrDefaultAsync(s => s.Id == r.ServiceId);
        if (service == null || service.ClinicId != r.ClinicId)
            return ServiceResult<BookingContext>.Invalid("Seçilen hizmet bu klinikte verilmiyor.", "ServiceId");
        if (!service.IsActive)
            return ServiceResult<BookingContext>.Invalid("Seçilen hizmet şu anda randevuya kapalı.", "ServiceId");

        var vet = await _db.Veterinarians.Include(v => v.Services).AsNoTracking().FirstOrDefaultAsync(v => v.Id == r.VeterinarianId);
        if (vet == null)
            return ServiceResult<BookingContext>.Invalid("Veteriner hekim bulunamadı.", "VeterinarianId");
        if (vet.ClinicId != r.ClinicId)
            return ServiceResult<BookingContext>.Invalid("Seçilen hekim bu klinikte çalışmıyor.", "VeterinarianId");
        if (!vet.Services.Any(s => s.Id == r.ServiceId))
            return ServiceResult<BookingContext>.Invalid($"{vet.FullName} \"{service.Name}\" hizmetini vermiyor.", "VeterinarianId");

        // Geçmiş saat veya 15 dakikalık ızgara dışı saat: girdi hatası (API: 400). Alan adı verilmez; formda üstte gösterilir.
        if (r.Start <= DateTime.Now)
            return ServiceResult<BookingContext>.Invalid("Geçmiş bir tarih veya saate randevu alınamaz.");
        if (!IsOnGrid(r.Start))
            return ServiceResult<BookingContext>.Invalid("Randevu saati 15 dakikalık aralıklarla seçilmelidir (ör. 10:00, 10:15, 10:30).");

        var ctx = await LoadContextAsync(service, vet.Id, DateOnly.FromDateTime(r.Start), r.PetId, excludeAppointmentId);
        // Saat geçerli ama uygun değilse "çakışma" (API: 409): kliniğin / hekimin saatleri veya mevcut randevularla çelişiyor
        var problem = CheckTime(ctx, r.Start);
        if (problem != null)
            return ServiceResult<BookingContext>.Conflict(problem);

        return ServiceResult<BookingContext>.Ok(ctx);
    }

    // 15 dakikalık ızgara: saniye, milisaniye ve daha küçük birimler (tick) dahil tam olarak 00/15/30/45 olmalı
    private static bool IsOnGrid(DateTime start) => start.Ticks % (SlotMinutes * TimeSpan.TicksPerMinute) == 0;

    // Hekimin o günkü aralıkları; uç uca veya üst üste olanlar tek aralık sayılır (10:00-12:00 + 12:00-14:00 = 10:00-14:00)
    private static List<(TimeOnly Start, TimeOnly End)> MergeRanges(IEnumerable<VetAvailability> slots)
    {
        var merged = new List<(TimeOnly Start, TimeOnly End)>();
        foreach (var s in slots.OrderBy(x => x.StartTime))
        {
            if (merged.Count > 0 && s.StartTime <= merged[^1].End)
            {
                if (s.EndTime > merged[^1].End)
                    merged[^1] = (merged[^1].Start, s.EndTime);
            }
            else
            {
                merged.Add((s.StartTime, s.EndTime));
            }
        }
        return merged;
    }

    // Saat kuralları. Uygunsa null, değilse kullanıcıya gösterilecek neden döner.
    private static string? CheckTime(BookingContext ctx, DateTime start)
    {
        var duration = ctx.Service.DurationMinutes;
        var end = start.AddMinutes(duration);
        var day = DayNames.Turkish(start.DayOfWeek);

        // 1) Gelecekte olmalı
        if (start <= DateTime.Now)
            return "Geçmiş bir tarih veya saate randevu alınamaz.";

        // 2) 15 dakikalık ızgarada olmalı
        if (!IsOnGrid(start))
            return "Randevu saati 15 dakikalık aralıklarla seçilmelidir (ör. 10:00, 10:15, 10:30).";

        // 3) Klinik o gün açık olmalı ve hizmet kapanıştan önce bitmeli
        var hours = ctx.ClinicHours;
        if (hours == null || !hours.IsOpen)
            return $"Klinik {day} günü kapalı.";
        var startTime = TimeOnly.FromDateTime(start);
        if (startTime < hours.OpenTime || startTime >= hours.CloseTime)
            return $"Seçilen saat kliniğin {day} çalışma saatleri ({hours.OpenTime:HH:mm}-{hours.CloseTime:HH:mm}) dışında.";
        if (end.Date != start.Date || TimeOnly.FromDateTime(end) > hours.CloseTime)
            return $"Hizmet süresi ({duration} dk) kliniğin kapanış saatini ({hours.CloseTime:HH:mm}) aşıyor.";

        // 4) Hekimin müsaitlik aralıklarından biri (uç uca olanlar birleştirilmiş) [başlangıç, bitiş) aralığını tamamen kapsamalı
        var endTime = TimeOnly.FromDateTime(end);
        if (!ctx.VetSlotsOfDay.Any())
            return $"{ctx.Vet.FullName} {day} günü çalışmıyor.";
        if (!ctx.VetRanges.Any(r => r.Start <= startTime && endTime <= r.End))
        {
            var ranges = string.Join(", ", ctx.VetSlotsOfDay.Select(s => $"{s.StartTime:HH:mm}-{s.EndTime:HH:mm}"));
            return $"{ctx.Vet.FullName} bu saatte müsait değil ({duration} dk sürecek hizmet aralığa sığmalı). {day} müsaitliği: {ranges}.";
        }

        // 5) Hekimin başka aktif randevusuyla çakışmamalı: iki aralık [s1,e1) ve [s2,e2), s1 < e2 ve s2 < e1 ise çakışır
        var vetClash = ctx.VetBusy.FirstOrDefault(a => a.StartTime < end && start < a.EndTime);
        if (vetClash != null)
            return $"{ctx.Vet.FullName} hekiminin {vetClash.StartTime:HH:mm}-{vetClash.EndTime:HH:mm} arasında başka bir randevusu var.";

        // 6) Aynı hayvanın başka bir aktif randevusuyla çakışmamalı (başka hekimde de olsa)
        var petClash = ctx.PetBusy.FirstOrDefault(a => a.StartTime < end && start < a.EndTime);
        if (petClash != null)
            return $"{ctx.PetName} için {petClash.StartTime:HH:mm}-{petClash.EndTime:HH:mm} arasında başka bir randevu var.";

        return null;
    }

    // ================= yardımcılar =================

    private Task<Appointment?> LoadForActionAsync(UserScope scope, int id) =>
        Visible(_db.Appointments, scope).Include(a => a.Pet).FirstOrDefaultAsync(a => a.Id == id);

    public bool CanChangeBooking(UserScope scope, Appointment appointment) => appointment.Pet.OwnerId == scope.UserId;

    public bool CanActAsVet(UserScope scope, Appointment appointment) => IsOwnVetOrAdmin(scope, appointment);

    private static bool IsOwnVetOrAdmin(UserScope scope, Appointment a) =>
        scope.IsAdmin || (scope.IsVet && a.VeterinarianId == scope.VeterinarianId);

    private static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}

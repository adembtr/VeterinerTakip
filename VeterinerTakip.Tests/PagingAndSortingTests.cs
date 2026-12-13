using Microsoft.AspNetCore.Identity;
using VeterinerTakip.Models;
using VeterinerTakip.Services;
using static VeterinerTakip.Tests.BookingTestDb;

namespace VeterinerTakip.Tests;

// Yönetim listeleri: sunucu tarafında sayfalama (20 / sayfa), toplam sayı, sıralama (beyaz liste) ve filtre birlikte.
public sealed class PagingAndSortingTests : IDisposable
{
    private const int AppointmentCount = 45;   // 25 Bekliyor, 5 Onaylandı, 5 Tamamlandı, 5 Reddedildi, 5 İptal
    private const int UserCount = 50;          // + BookingTestDb'deki 2 rolsüz kullanıcı

    private readonly BookingTestDb _db = new();

    public void Dispose() => _db.Dispose();

    // ---------- örnek veri ----------

    private static DateTime BaseStart => NextWeek(DayOfWeek.Monday, "08:00");

    private static AppointmentStatus StatusFor(int i) => i switch
    {
        < 25 => AppointmentStatus.Bekliyor,
        < 30 => AppointmentStatus.Onaylandi,
        < 35 => AppointmentStatus.Tamamlandi,
        < 40 => AppointmentStatus.Reddedildi,
        _ => AppointmentStatus.Iptal
    };

    // Kurallar atlanarak doğrudan eklenir. i. randevu: başlangıç = taban + 30 dk * i (tarih sırası = Id sırası);
    // çift i -> Ayşe, tek i -> Mert hekimi; i % 3 == 0 -> "Diğer Sahip"in hayvanı, diğerleri -> "Deneme Sahip"in hayvanı.
    private void SeedAppointments()
    {
        for (var i = 0; i < AppointmentCount; i++)
            _db.AddExistingAppointment(BaseStart.AddMinutes(30 * i), StatusFor(i),
                petId: i % 3 == 0 ? _db.OtherOwnerPetId : _db.PetId,
                vetId: i % 2 == 0 ? _db.VetId : _db.SecondVetId);
    }

    private static int Rank(AppointmentStatus s) => s switch
    {
        AppointmentStatus.Bekliyor => 0, AppointmentStatus.Onaylandi => 1, AppointmentStatus.Tamamlandi => 2,
        AppointmentStatus.Reddedildi => 3, _ => 4
    };

    private void SeedUsers()
    {
        using var db = _db.NewContext();
        var roles = new[] { Roles.Admin, Roles.Uye, Roles.Veteriner }
            .Select(n => new IdentityRole { Id = "role-" + n, Name = n, NormalizedName = n.ToUpperInvariant() }).ToList();
        db.Roles.AddRange(roles);
        for (var i = 0; i < UserCount; i++)
        {
            var id = $"user-{i:00}";
            // Ad sırası ile soyad sırası ters: ada göre sıralamanın soyada değil önce ada baktığı görülür
            db.Users.Add(new ApplicationUser
            {
                Id = id, UserName = $"k{i:00}@test.local", Email = $"{(char)('z' - i % 26)}{i:00}@test.local",
                FirstName = $"Kullanici{i:00}", LastName = $"Soyad{UserCount - i:00}",
                CreatedAt = new DateTime(2026, 1, 1).AddDays(i)
            });
            var role = i < 10 ? Roles.Admin : i < 40 ? Roles.Uye : Roles.Veteriner;
            db.UserRoles.Add(new IdentityUserRole<string> { UserId = id, RoleId = "role-" + role });
        }
        db.SaveChanges();
    }

    // ================= Randevular: sayfalama =================

    [Fact]
    public async Task Appointments_PageSizeIsTwenty_AndTotalCountCoversAllRows()
    {
        SeedAppointments();

        var first = await _db.NewService().GetPagedAsync(_db.Admin, null, null, null, 1);
        var last = await _db.NewService().GetPagedAsync(_db.Admin, null, null, null, 3);

        Assert.Equal(20, first.PageSize);
        Assert.Equal(20, first.Items.Count);
        Assert.Equal(AppointmentCount, first.TotalCount);
        Assert.Equal(3, first.TotalPages);
        Assert.Equal(5, last.Items.Count);
    }

    [Fact]
    public async Task Appointments_PagerTextRange_IsFirstToLastOverTotal()
    {
        SeedAppointments();

        var page2 = await _db.NewService().GetPagedAsync(_db.Admin, null, null, null, 2);
        var page3 = await _db.NewService().GetPagedAsync(_db.Admin, null, null, null, 3);

        Assert.Equal((21, 40, 45), (page2.FirstItem, page2.LastItem, page2.TotalCount));
        Assert.Equal((41, 45, 45), (page3.FirstItem, page3.LastItem, page3.TotalCount));
        Assert.True(page2.HasPrevious);
        Assert.True(page2.HasNext);
        Assert.False(page3.HasNext);
    }

    [Theory]
    [InlineData(AppointmentSortKeys.Date)]
    [InlineData(AppointmentSortKeys.Status)]
    [InlineData(AppointmentSortKeys.Vet)]
    [InlineData(AppointmentSortKeys.Member)]
    [InlineData(AppointmentSortKeys.Pet)]
    public async Task Appointments_Pages_NeverRepeatOrLoseARow_WhateverTheSort(string sort)
    {
        SeedAppointments();

        var ids = new List<int>();
        for (var page = 1; page <= 3; page++)
            ids.AddRange((await _db.NewService().GetPagedAsync(_db.Admin, null, sort, "asc", page)).Items.Select(a => a.Id));

        Assert.Equal(AppointmentCount, ids.Count);
        Assert.Equal(AppointmentCount, ids.Distinct().Count());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    [InlineData(null)]
    public async Task Appointments_PageBelowOneOrMissing_FallsBackToFirstPage(int? page)
    {
        SeedAppointments();

        var result = await _db.NewService().GetPagedAsync(_db.Admin, null, null, null, page);

        Assert.Equal(1, result.Page);
        Assert.Equal(20, result.Items.Count);
    }

    [Fact]
    public async Task Appointments_PageBeyondTheEnd_ShowsTheLastPage()
    {
        SeedAppointments();

        var result = await _db.NewService().GetPagedAsync(_db.Admin, null, null, null, 99);

        Assert.Equal(3, result.Page);
        Assert.Equal(5, result.Items.Count);
    }

    [Fact]
    public async Task Appointments_NoRows_GivesOneEmptyPage()
    {
        var result = await _db.NewService().GetPagedAsync(_db.Admin, null, null, null, 1);

        Assert.Empty(result.Items);
        Assert.Equal((1, 1, 0, 0), (result.Page, result.TotalPages, result.FirstItem, result.LastItem));
    }

    // ================= Randevular: sıralama =================

    [Fact]
    public async Task Appointments_DefaultSort_IsDateNewestFirst()
    {
        SeedAppointments();

        var result = await _db.NewService().GetPagedAsync(_db.Admin, null, null, null, 1);

        Assert.Equal((AppointmentSortKeys.Date, true), (result.Sort, result.Descending));
        Assert.Equal(BaseStart.AddMinutes(30 * (AppointmentCount - 1)), result.Items[0].StartTime);
        Assert.Equal(result.Items.OrderByDescending(a => a.StartTime).Select(a => a.Id), result.Items.Select(a => a.Id));
    }

    [Fact]
    public async Task Appointments_SortByDateAscending_PutsOldestFirstAcrossPages()
    {
        SeedAppointments();

        var page1 = await _db.NewService().GetPagedAsync(_db.Admin, null, "date", "asc", 1);
        var page2 = await _db.NewService().GetPagedAsync(_db.Admin, null, "date", "asc", 2);

        Assert.Equal(BaseStart, page1.Items[0].StartTime);
        Assert.Equal(BaseStart.AddMinutes(30 * 20), page2.Items[0].StartTime);
    }

    [Theory]
    [InlineData("asc")]
    [InlineData("desc")]
    public async Task Appointments_SortByStatus_FollowsWorkflowOrder(string dir)
    {
        SeedAppointments();

        var all = new List<AppointmentStatus>();
        for (var page = 1; page <= 3; page++)
            all.AddRange((await _db.NewService().GetPagedAsync(_db.Admin, null, "status", dir, page)).Items.Select(a => a.Status));

        var ranks = all.Select(Rank).ToList();
        Assert.Equal(dir == "asc" ? ranks.Order() : ranks.OrderDescending(), ranks);
    }

    [Theory]
    [InlineData("asc", "Ayşe")]
    [InlineData("desc", "Mert")]
    public async Task Appointments_SortByVet_UsesVetName(string dir, string expectedFirstName)
    {
        SeedAppointments();

        var result = await _db.NewService().GetPagedAsync(_db.Admin, null, "vet", dir, 1);

        Assert.All(result.Items, a => Assert.Equal(expectedFirstName, a.Veterinarian.FirstName));
    }

    [Theory]
    [InlineData("asc", "Deneme")]
    [InlineData("desc", "Diğer")]
    public async Task Appointments_SortByMember_UsesOwnerName(string dir, string expectedFirstOwner)
    {
        SeedAppointments();

        var result = await _db.NewService().GetPagedAsync(_db.Admin, null, "member", dir, 1);

        Assert.Equal(expectedFirstOwner, result.Items[0].Pet.Owner.FirstName);
    }

    [Fact]
    public async Task Appointments_SortKeyOutsideTheWhitelist_FallsBackToDefault()
    {
        SeedAppointments();

        var result = await _db.NewService().GetPagedAsync(_db.Admin, null, "Price; DROP TABLE Appointments", "sideways", 1);

        Assert.Equal((AppointmentSortKeys.Date, true), (result.Sort, result.Descending));
        Assert.Equal(AppointmentCount, result.TotalCount);
        Assert.Equal(BaseStart.AddMinutes(30 * (AppointmentCount - 1)), result.Items[0].StartTime);
    }

    [Fact]
    public async Task Appointments_InvalidDirection_UsesTheKeysDefaultDirection()
    {
        SeedAppointments();

        var byStatus = await _db.NewService().GetPagedAsync(_db.Admin, null, "status", "up", 1);

        Assert.Equal(("status", false), (byStatus.Sort, byStatus.Descending));
    }

    // ================= Randevular: filtre + sayfalama + kapsam =================

    [Fact]
    public async Task Appointments_FilterAndPaging_WorkTogether()
    {
        SeedAppointments();
        var filter = new AppointmentFilter { Status = AppointmentStatus.Bekliyor };

        var page1 = await _db.NewService().GetPagedAsync(_db.Admin, filter, "date", "asc", 1);
        var page2 = await _db.NewService().GetPagedAsync(_db.Admin, filter, "date", "asc", 2);

        Assert.Equal(25, page1.TotalCount);
        Assert.Equal(20, page1.Items.Count);
        Assert.Equal(5, page2.Items.Count);
        Assert.All(page1.Items.Concat(page2.Items), a => Assert.Equal(AppointmentStatus.Bekliyor, a.Status));
    }

    [Fact]
    public async Task Appointments_VetFilter_ChangesTotalAndStartsAtPageOne()
    {
        SeedAppointments();
        var filter = new AppointmentFilter { VeterinarianId = _db.SecondVetId };

        var result = await _db.NewService().GetPagedAsync(_db.Admin, filter, null, null, 1);

        Assert.Equal(22, result.TotalCount);
        Assert.Equal(2, result.TotalPages);
        Assert.Equal(1, result.Page);
    }

    [Fact]
    public async Task Appointments_Paging_StillRespectsUserScope()
    {
        SeedAppointments();

        var asMember = await _db.NewService().GetPagedAsync(_db.OtherOwner, null, null, null, 1);
        var asOwner = await _db.NewService().GetPagedAsync(_db.Owner, null, null, null, 1);

        Assert.Equal(15, asMember.TotalCount);   // i % 3 == 0 -> 15 randevu
        Assert.Equal(30, asOwner.TotalCount);
    }

    // ================= Kullanıcılar =================

    [Fact]
    public async Task Users_PageSizeIsTwenty_AndTotalCountCoversAllRows()
    {
        SeedUsers();

        var page1 = await _db.NewUserAdminService().SearchPagedAsync(null, null, null, null, 1);
        var page3 = await _db.NewUserAdminService().SearchPagedAsync(null, null, null, null, 3);

        Assert.Equal(20, page1.Items.Count);
        Assert.Equal(UserCount + 2, page1.TotalCount);
        Assert.Equal(3, page1.TotalPages);
        Assert.Equal(12, page3.Items.Count);
        Assert.Equal((41, 52), (page3.FirstItem, page3.LastItem));
    }

    [Theory]
    [InlineData(UserSortKeys.Name)]
    [InlineData(UserSortKeys.Email)]
    [InlineData(UserSortKeys.Role)]
    [InlineData(UserSortKeys.Date)]
    public async Task Users_Pages_NeverRepeatOrLoseARow_WhateverTheSort(string sort)
    {
        SeedUsers();

        var ids = new List<string>();
        for (var page = 1; page <= 3; page++)
            ids.AddRange((await _db.NewUserAdminService().SearchPagedAsync(null, null, sort, "desc", page)).Items.Select(u => u.Id));

        Assert.Equal(UserCount + 2, ids.Count);
        Assert.Equal(ids.Count, ids.Distinct().Count());
    }

    [Fact]
    public async Task Users_DefaultSort_IsNameAscending()
    {
        SeedUsers();

        var result = await _db.NewUserAdminService().SearchPagedAsync(null, null, null, null, 1);

        Assert.Equal((UserSortKeys.Name, false), (result.Sort, result.Descending));
        var names = result.Items.Select(u => u.FullName).ToList();
        Assert.Equal(names.Order(StringComparer.Ordinal), names);
    }

    [Fact]
    public async Task Users_SortByNameDescending_ReversesTheOrder()
    {
        SeedUsers();

        var result = await _db.NewUserAdminService().SearchPagedAsync(null, null, "name", "desc", 1);

        Assert.Equal("Kullanici49 Soyad01", result.Items[0].FullName);
    }

    [Fact]
    public async Task Users_SortByEmail_OrdersByEmailNotName()
    {
        SeedUsers();

        var result = await _db.NewUserAdminService().SearchPagedAsync(null, null, "email", "asc", 1);

        var emails = result.Items.Select(u => u.Email).ToList();
        Assert.Equal(emails.Order(StringComparer.Ordinal), emails);
        Assert.NotEqual(result.Items.Select(u => u.FullName).Order(StringComparer.Ordinal), result.Items.Select(u => u.FullName));
    }

    [Theory]
    [InlineData("asc")]
    [InlineData("desc")]
    public async Task Users_SortByRole_GroupsByRoleName(string dir)
    {
        SeedUsers();

        var roles = new List<string>();
        for (var page = 1; page <= 3; page++)
            roles.AddRange((await _db.NewUserAdminService().SearchPagedAsync(null, null, "role", dir, page)).Items.Select(u => u.Role ?? ""));

        Assert.Equal(dir == "asc" ? roles.Order(StringComparer.Ordinal) : roles.OrderDescending(StringComparer.Ordinal), roles);
    }

    [Theory]
    [InlineData("asc", "Kullanici00")]
    [InlineData("desc", "Kullanici49")]
    public async Task Users_SortByRegistrationDate_UsesCreatedAt(string dir, string expectedFirstName)
    {
        SeedUsers();

        // BookingTestDb'deki iki kullanıcı "şimdi" kayıtlı sayılır (en yeni), bu yüzden tarihe göre azalanda onlar öndedir
        var result = await _db.NewUserAdminService().SearchPagedAsync(null, null, "date", dir, 1);

        var seeded = result.Items.Where(u => u.FullName.StartsWith("Kullanici")).ToList();
        Assert.StartsWith(expectedFirstName, seeded[0].FullName);
    }

    [Fact]
    public async Task Users_RoleFilterAndPaging_WorkTogether()
    {
        SeedUsers();

        var page1 = await _db.NewUserAdminService().SearchPagedAsync(null, Roles.Uye, null, null, 1);
        var page2 = await _db.NewUserAdminService().SearchPagedAsync(null, Roles.Uye, null, null, 2);

        Assert.Equal(30, page1.TotalCount);
        Assert.Equal(20, page1.Items.Count);
        Assert.Equal(10, page2.Items.Count);
        Assert.All(page1.Items.Concat(page2.Items), u => Assert.Equal(Roles.Uye, u.Role));
    }

    [Fact]
    public async Task Users_SearchAndPaging_WorkTogether()
    {
        SeedUsers();

        var page3 = await _db.NewUserAdminService().SearchPagedAsync("Kullanici", null, "name", "asc", 3);

        Assert.Equal(UserCount, page3.TotalCount);
        Assert.Equal(10, page3.Items.Count);
        Assert.All(page3.Items, u => Assert.StartsWith("Kullanici", u.FullName));
    }

    [Fact]
    public async Task Users_SortKeyOutsideTheWhitelist_FallsBackToDefault()
    {
        SeedUsers();

        var result = await _db.NewUserAdminService().SearchPagedAsync(null, null, "PasswordHash; --", "x", 1);

        Assert.Equal((UserSortKeys.Name, false), (result.Sort, result.Descending));
        Assert.Equal(UserCount + 2, result.TotalCount);
    }

    [Fact]
    public async Task Users_PageBeyondTheEnd_ShowsTheLastPage_AndInvalidPageTheFirst()
    {
        SeedUsers();

        var beyond = await _db.NewUserAdminService().SearchPagedAsync(null, null, null, null, 99);
        var invalid = await _db.NewUserAdminService().SearchPagedAsync(null, null, null, null, -1);

        Assert.Equal(3, beyond.Page);
        Assert.Equal(1, invalid.Page);
    }
}

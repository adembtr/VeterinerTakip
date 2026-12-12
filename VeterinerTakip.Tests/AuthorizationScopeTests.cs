using VeterinerTakip.Models;
using VeterinerTakip.Services;
using static VeterinerTakip.Tests.BookingTestDb;

namespace VeterinerTakip.Tests;

// Yetki kapsamı (IDOR koruması). Servisler denetleyicilerin yaptığı gibi doğrudan çağrılır.
// Servislerin ret biçimi: görünmeyen kayıt -> null / ServiceResult NotFound ("yok" gibi davranır),
// görünen ama işlem yetkisi olmayan kayıt -> ServiceResult Forbidden.
// Üye A = Owner (Pamuk, Tarçın), üye B = OtherOwner (Duman). Hekim = Vet, diğer hekim = SecondVet.
public sealed class AuthorizationScopeTests : IDisposable
{
    private readonly BookingTestDb _db = new();

    public void Dispose() => _db.Dispose();

    private static DateTime PastMorning => DateTime.Today.AddDays(-3).AddHours(10);

    private static Vaccination NewVaccination(int petId, int id = 0) => new()
    {
        Id = id, PetId = petId, VaccineName = "Karma Aşı",
        DateGiven = DateOnly.FromDateTime(DateTime.Today.AddDays(-7))
    };

    private async Task<Pet> LoadPetAsOwnerAsync(UserScope owner, int petId) =>
        (await _db.NewPetService().GetDetailsAsync(owner, petId))!;

    // ================= Üye: evcil hayvan =================

    [Fact]
    public async Task Member_CannotSeeAnotherMembersPet()
    {
        var pets = _db.NewPetService();

        Assert.Null(await pets.GetDetailsAsync(_db.Owner, _db.OtherOwnerPetId));
        Assert.DoesNotContain(await pets.GetListAsync(_db.Owner), p => p.Id == _db.OtherOwnerPetId);
    }

    [Fact]
    public async Task Member_CanSeeOwnPet()
    {
        var pets = _db.NewPetService();

        Assert.NotNull(await pets.GetDetailsAsync(_db.Owner, _db.PetId));
        Assert.Contains(await pets.GetListAsync(_db.Owner), p => p.Id == _db.PetId);
    }

    [Fact]
    public async Task Member_CannotUpdateAnotherMembersPet()
    {
        var pet = await LoadPetAsOwnerAsync(_db.OtherOwner, _db.OtherOwnerPetId);
        pet.Name = "Değişti";

        var result = await _db.NewPetService().UpdateAsync(_db.Owner, pet, photo: null, removePhoto: false);

        Assert.Equal(ResultStatus.NotFound, result.Status);
        Assert.Equal("Duman", (await LoadPetAsOwnerAsync(_db.OtherOwner, _db.OtherOwnerPetId)).Name);
    }

    [Fact]
    public async Task Member_CanUpdateOwnPet()
    {
        var pet = await LoadPetAsOwnerAsync(_db.Owner, _db.PetId);
        pet.Name = "Pamuk Hanım";

        var result = await _db.NewPetService().UpdateAsync(_db.Owner, pet, photo: null, removePhoto: false);

        Assert.True(result.Succeeded, result.Message);
        Assert.Equal("Pamuk Hanım", (await LoadPetAsOwnerAsync(_db.Owner, _db.PetId)).Name);
    }

    [Fact]
    public async Task Member_CannotDeleteAnotherMembersPet()
    {
        var result = await _db.NewPetService().DeleteAsync(_db.Owner, _db.OtherOwnerPetId);

        Assert.Equal(ResultStatus.NotFound, result.Status);
        Assert.True(_db.PetExists(_db.OtherOwnerPetId));
    }

    [Fact]
    public async Task Member_CanDeleteOwnPet()
    {
        var result = await _db.NewPetService().DeleteAsync(_db.Owner, _db.PetId);

        Assert.True(result.Succeeded, result.Message);
        Assert.False(_db.PetExists(_db.PetId));
    }

    // ================= Üye: aşılar =================

    [Fact]
    public async Task Member_CannotReadAnotherMembersPetVaccinations()
    {
        var vaccinationId = _db.AddVaccination(_db.OtherOwnerPetId);
        var vaccinations = _db.NewVaccinationService();

        Assert.Null(await vaccinations.GetForPetAsync(_db.Owner, _db.OtherOwnerPetId));
        Assert.Null(await vaccinations.GetByIdAsync(_db.Owner, vaccinationId));
        Assert.DoesNotContain(await vaccinations.GetScheduleAsync(_db.Owner), i => i.PetName == "Duman");
    }

    [Fact]
    public async Task Member_CannotAddVaccinationToAnotherMembersPet()
    {
        var result = await _db.NewVaccinationService().CreateAsync(_db.Owner, NewVaccination(_db.OtherOwnerPetId));

        Assert.Equal(ResultStatus.NotFound, result.Status);
    }

    [Fact]
    public async Task Member_CannotUpdateAnotherMembersPetVaccination()
    {
        var vaccinationId = _db.AddVaccination(_db.OtherOwnerPetId);

        var result = await _db.NewVaccinationService().UpdateAsync(_db.Owner, NewVaccination(_db.OtherOwnerPetId, vaccinationId));

        Assert.Equal(ResultStatus.NotFound, result.Status);
        Assert.Equal("Kuduz Aşısı", (await _db.NewVaccinationService().GetByIdAsync(_db.OtherOwner, vaccinationId))!.VaccineName);
    }

    [Fact]
    public async Task Member_CannotDeleteAnotherMembersPetVaccination()
    {
        var vaccinationId = _db.AddVaccination(_db.OtherOwnerPetId);

        var result = await _db.NewVaccinationService().DeleteAsync(_db.Owner, vaccinationId);

        Assert.Equal(ResultStatus.NotFound, result.Status);
        Assert.True(_db.VaccinationExists(vaccinationId));
    }

    [Fact]
    public async Task Member_CanReadAndManageOwnPetVaccinations()
    {
        var vaccinationId = _db.AddVaccination(_db.PetId);
        var vaccinations = _db.NewVaccinationService();

        Assert.NotNull(await vaccinations.GetForPetAsync(_db.Owner, _db.PetId));
        Assert.NotNull(await vaccinations.GetByIdAsync(_db.Owner, vaccinationId));
        Assert.True((await _db.NewVaccinationService().CreateAsync(_db.Owner, NewVaccination(_db.PetId))).Succeeded);
        Assert.True((await _db.NewVaccinationService().UpdateAsync(_db.Owner, NewVaccination(_db.PetId, vaccinationId))).Succeeded);
        Assert.True((await _db.NewVaccinationService().DeleteAsync(_db.Owner, vaccinationId)).Succeeded);
    }

    // ================= Üye: randevular =================

    [Fact]
    public async Task Member_CannotSeeAnotherMembersAppointment()
    {
        var id = _db.AddExistingAppointment(NextWeek(DayOfWeek.Monday, "10:00"), AppointmentStatus.Bekliyor, petId: _db.OtherOwnerPetId);
        var appointments = _db.NewService();

        Assert.Null(await appointments.GetDetailsAsync(_db.Owner, id));
        Assert.DoesNotContain(await appointments.GetListAsync(_db.Owner), a => a.Id == id);
    }

    [Fact]
    public async Task Member_CannotCancelAnotherMembersAppointment()
    {
        var id = _db.AddExistingAppointment(NextWeek(DayOfWeek.Monday, "10:00"), AppointmentStatus.Bekliyor, petId: _db.OtherOwnerPetId);

        var result = await _db.NewService().CancelAsync(_db.Owner, id);

        Assert.Equal(ResultStatus.NotFound, result.Status);
        Assert.Equal(AppointmentStatus.Bekliyor, _db.StatusOf(id));
    }

    [Fact]
    public async Task Member_CanSeeAndCancelOwnAppointment()
    {
        var id = _db.AddExistingAppointment(NextWeek(DayOfWeek.Monday, "10:00"), AppointmentStatus.Bekliyor, petId: _db.PetId);

        Assert.NotNull(await _db.NewService().GetDetailsAsync(_db.Owner, id));
        var result = await _db.NewService().CancelAsync(_db.Owner, id);

        Assert.True(result.Succeeded, result.Message);
        Assert.Equal(AppointmentStatus.Iptal, _db.StatusOf(id));
    }

    [Fact]
    public async Task Member_CannotBookForAnotherMembersPet()
    {
        var request = _db.Request(NextWeek(DayOfWeek.Monday, "10:00"), petId: _db.OtherOwnerPetId);

        var result = await _db.NewService().BookAsync(_db.Owner, request);

        Assert.Equal(ResultStatus.NotFound, result.Status);
        Assert.Equal("PetId", result.Field);
        Assert.Equal(0, _db.CountAppointments());
    }

    [Fact]
    public async Task Member_CanBookForOwnPet()
    {
        var result = await _db.NewService().BookAsync(_db.Owner, _db.Request(NextWeek(DayOfWeek.Monday, "10:00")));

        Assert.True(result.Succeeded, result.Message);
    }

    // ================= Hekim: randevular =================

    public enum VetAction { Approve, Reject, CompleteWithExamNote }

    // Onay / red bekleyen gelecek randevu ister; muayene notu saati gelmiş onaylı randevu ister
    private int AddAppointmentFor(VetAction action) => action == VetAction.CompleteWithExamNote
        ? _db.AddExistingAppointment(PastMorning, AppointmentStatus.Onaylandi, petId: _db.OtherOwnerPetId)
        : _db.AddExistingAppointment(NextWeek(DayOfWeek.Monday, "10:00"), AppointmentStatus.Bekliyor, petId: _db.OtherOwnerPetId);

    private Task<ServiceResult> RunAsync(VetAction action, UserScope vet, int id)
    {
        var service = _db.NewService();
        return action switch
        {
            VetAction.Approve => service.ApproveAsync(vet, id),
            VetAction.Reject => service.RejectAsync(vet, id, "Bu saatte ameliyattayım."),
            _ => service.SaveExamNoteAsync(vet, id, new ExaminationNote { Diagnosis = "Sağlıklı" })
        };
    }

    [Theory]
    [InlineData(VetAction.Approve, AppointmentStatus.Onaylandi)]
    [InlineData(VetAction.Reject, AppointmentStatus.Reddedildi)]
    [InlineData(VetAction.CompleteWithExamNote, AppointmentStatus.Tamamlandi)]
    public async Task Vet_CanActOnOwnAppointment(VetAction action, AppointmentStatus expected)
    {
        var id = AddAppointmentFor(action);

        var result = await RunAsync(action, _db.Vet, id);

        Assert.True(result.Succeeded, result.Message);
        Assert.Equal(expected, _db.StatusOf(id));
    }

    [Theory]
    [InlineData(VetAction.Approve)]
    [InlineData(VetAction.Reject)]
    [InlineData(VetAction.CompleteWithExamNote)]
    public async Task Vet_CannotActOnAnotherVetsAppointment(VetAction action)
    {
        var id = AddAppointmentFor(action);
        var before = _db.StatusOf(id);

        var result = await RunAsync(action, _db.SecondVet, id);

        Assert.Equal(ResultStatus.NotFound, result.Status);
        Assert.Equal(before, _db.StatusOf(id));
    }

    [Fact]
    public async Task Vet_SeesOwnAppointment_ButNotAnotherVets()
    {
        var id = _db.AddExistingAppointment(NextWeek(DayOfWeek.Monday, "10:00"), AppointmentStatus.Bekliyor, petId: _db.OtherOwnerPetId);

        Assert.NotNull(await _db.NewService().GetDetailsAsync(_db.Vet, id));
        Assert.Null(await _db.NewService().GetDetailsAsync(_db.SecondVet, id));
        Assert.DoesNotContain(await _db.NewService().GetListAsync(_db.SecondVet), a => a.Id == id);
    }

    // Hekim kendi randevusunu görür ama iptal hakkı sadece hayvan sahibinde (veya adminde)
    [Fact]
    public async Task Vet_CannotCancelOwnersAppointment()
    {
        var id = _db.AddExistingAppointment(NextWeek(DayOfWeek.Monday, "10:00"), AppointmentStatus.Bekliyor, petId: _db.OtherOwnerPetId);

        var result = await _db.NewService().CancelAsync(_db.Vet, id);

        Assert.Equal(ResultStatus.Forbidden, result.Status);
        Assert.Equal(AppointmentStatus.Bekliyor, _db.StatusOf(id));
    }

    // ================= Hekim: hasta (hayvan) ve aşı erişimi =================

    [Theory]
    [InlineData(AppointmentStatus.Bekliyor)]
    [InlineData(AppointmentStatus.Onaylandi)]
    [InlineData(AppointmentStatus.Tamamlandi)]
    public async Task Vet_WithActiveOrCompletedAppointment_CanSeePetAndVaccinations(AppointmentStatus status)
    {
        _db.AddExistingAppointment(PastMorning, status, petId: _db.OtherOwnerPetId);
        _db.AddVaccination(_db.OtherOwnerPetId);

        Assert.NotNull(await _db.NewPetService().GetDetailsAsync(_db.Vet, _db.OtherOwnerPetId));
        Assert.NotEmpty((await _db.NewVaccinationService().GetForPetAsync(_db.Vet, _db.OtherOwnerPetId))!);
    }

    [Theory]
    [InlineData(AppointmentStatus.Iptal)]
    [InlineData(AppointmentStatus.Reddedildi)]
    public async Task Vet_WithOnlyCancelledOrRejectedAppointment_CannotSeePet(AppointmentStatus status)
    {
        _db.AddExistingAppointment(NextWeek(DayOfWeek.Monday, "10:00"), status, petId: _db.OtherOwnerPetId);

        Assert.Null(await _db.NewPetService().GetDetailsAsync(_db.Vet, _db.OtherOwnerPetId));
        Assert.DoesNotContain(await _db.NewPetService().GetListAsync(_db.Vet), p => p.Id == _db.OtherOwnerPetId);
        Assert.Null(await _db.NewVaccinationService().GetForPetAsync(_db.Vet, _db.OtherOwnerPetId));
    }

    [Theory]
    [InlineData(AppointmentStatus.Iptal)]
    [InlineData(AppointmentStatus.Reddedildi)]
    public async Task Vet_WithOnlyCancelledOrRejectedAppointment_CannotAddVaccination(AppointmentStatus status)
    {
        _db.AddExistingAppointment(NextWeek(DayOfWeek.Monday, "10:00"), status, petId: _db.OtherOwnerPetId);

        var result = await _db.NewVaccinationService().CreateAsync(_db.Vet, NewVaccination(_db.OtherOwnerPetId));

        Assert.Equal(ResultStatus.NotFound, result.Status);
    }

    [Fact]
    public async Task Vet_CanAddVaccinationForOwnPatient()
    {
        _db.AddExistingAppointment(NextWeek(DayOfWeek.Monday, "10:00"), AppointmentStatus.Onaylandi, petId: _db.OtherOwnerPetId);

        var result = await _db.NewVaccinationService().CreateAsync(_db.Vet, NewVaccination(_db.OtherOwnerPetId));

        Assert.True(result.Succeeded, result.Message);
    }

    [Fact]
    public async Task Vet_CannotSeePatientOfAnotherVet()
    {
        _db.AddExistingAppointment(NextWeek(DayOfWeek.Monday, "10:00"), AppointmentStatus.Onaylandi, petId: _db.OtherOwnerPetId);

        Assert.Null(await _db.NewPetService().GetDetailsAsync(_db.SecondVet, _db.OtherOwnerPetId));
        Assert.Equal(ResultStatus.NotFound,
            (await _db.NewVaccinationService().CreateAsync(_db.SecondVet, NewVaccination(_db.OtherOwnerPetId))).Status);
    }

    // Hekim hastasını görür ama hayvan bilgisi salt okunurdur
    [Fact]
    public async Task Vet_CannotUpdatePatientPet()
    {
        _db.AddExistingAppointment(NextWeek(DayOfWeek.Monday, "10:00"), AppointmentStatus.Onaylandi, petId: _db.OtherOwnerPetId);
        var pet = await LoadPetAsOwnerAsync(_db.OtherOwner, _db.OtherOwnerPetId);
        pet.Name = "Değişti";

        var result = await _db.NewPetService().UpdateAsync(_db.Vet, pet, photo: null, removePhoto: false);

        Assert.Equal(ResultStatus.Forbidden, result.Status);
        Assert.Equal("Duman", (await LoadPetAsOwnerAsync(_db.OtherOwner, _db.OtherOwnerPetId)).Name);
    }

    [Fact]
    public async Task Vet_CannotDeletePatientPet()
    {
        _db.AddExistingAppointment(NextWeek(DayOfWeek.Monday, "10:00"), AppointmentStatus.Onaylandi, petId: _db.OtherOwnerPetId);

        var result = await _db.NewPetService().DeleteAsync(_db.Vet, _db.OtherOwnerPetId);

        Assert.Equal(ResultStatus.Forbidden, result.Status);
        Assert.True(_db.PetExists(_db.OtherOwnerPetId));
    }
}

using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VeterinerTakip.Models;

namespace VeterinerTakip.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
    {
    }

    public DbSet<Clinic> Clinics => Set<Clinic>();
    public DbSet<ClinicWorkingHour> ClinicWorkingHours => Set<ClinicWorkingHour>();
    public DbSet<Service> Services => Set<Service>();
    public DbSet<Specialty> Specialties => Set<Specialty>();
    public DbSet<Veterinarian> Veterinarians => Set<Veterinarian>();
    public DbSet<VetAvailability> VetAvailabilities => Set<VetAvailability>();
    public DbSet<Pet> Pets => Set<Pet>();
    public DbSet<Vaccination> Vaccinations => Set<Vaccination>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<ExaminationNote> ExaminationNotes => Set<ExaminationNote>();
    public DbSet<ApiToken> ApiTokens => Set<ApiToken>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        // Identity tablolarını (AspNetUsers, AspNetRoles ...) oluşturur; önce çağrılmalı.
        base.OnModelCreating(builder);

        // ---- Klinik ve çalışma saatleri ----
        builder.Entity<ClinicWorkingHour>(e =>
        {
            e.HasOne(w => w.Clinic).WithMany(c => c.WorkingHours)
                .HasForeignKey(w => w.ClinicId).OnDelete(DeleteBehavior.Cascade);
            // Bir kliniğin her günü için tek kayıt
            e.HasIndex(w => new { w.ClinicId, w.DayOfWeek }).IsUnique();
        });

        // ---- Hizmet ----
        builder.Entity<Service>(e =>
        {
            e.HasOne(s => s.Clinic).WithMany(c => c.Services)
                .HasForeignKey(s => s.ClinicId).OnDelete(DeleteBehavior.Cascade);
            // Aynı klinikte aynı isimde iki hizmet olamaz (farklı kliniklerde olabilir)
            e.HasIndex(s => new { s.ClinicId, s.Name }).IsUnique();
            // SQLite decimal türünü desteklemez: double olarak saklanır (sıralama/toplama SQL'de çalışsın diye)
            e.Property(s => s.Price).HasConversion<double>();
        });

        // ---- Uzmanlık alanı ----
        builder.Entity<Specialty>().HasIndex(s => s.Name).IsUnique();

        // ---- Veteriner ----
        builder.Entity<Veterinarian>(e =>
        {
            e.HasOne(v => v.Clinic).WithMany(c => c.Veterinarians)
                .HasForeignKey(v => v.ClinicId).OnDelete(DeleteBehavior.Cascade);

            // 1-1 isteğe bağlı kullanıcı hesabı. Hesap silinirse hekim kaydı (ve randevu geçmişi) kalır, UserId boşalır.
            e.HasOne(v => v.User).WithOne(u => u.Veterinarian)
                .HasForeignKey<Veterinarian>(v => v.UserId).OnDelete(DeleteBehavior.SetNull);

            // Çoka-çok ilişkiler: EF ara tabloyu kendisi oluşturur
            e.HasMany(v => v.Specialties).WithMany(s => s.Veterinarians)
                .UsingEntity(j => j.ToTable("VeterinarianSpecialties"));
            e.HasMany(v => v.Services).WithMany(s => s.Veterinarians)
                .UsingEntity(j => j.ToTable("VeterinarianServices"));
        });

        builder.Entity<VetAvailability>()
            .HasOne(a => a.Veterinarian).WithMany(v => v.Availabilities)
            .HasForeignKey(a => a.VeterinarianId).OnDelete(DeleteBehavior.Cascade);

        // ---- Evcil hayvan ve aşı ----
        builder.Entity<Pet>(e =>
        {
            e.HasOne(p => p.Owner).WithMany(u => u.Pets)
                .HasForeignKey(p => p.OwnerId).OnDelete(DeleteBehavior.Cascade);
            e.Property(p => p.WeightKg).HasConversion<double>();
            e.Property(p => p.Gender).HasConversion<string>().HasMaxLength(20);
        });

        builder.Entity<Vaccination>()
            .HasOne(v => v.Pet).WithMany(p => p.Vaccinations)
            .HasForeignKey(v => v.PetId).OnDelete(DeleteBehavior.Cascade);

        // ---- Randevu ----
        builder.Entity<Appointment>(e =>
        {
            e.HasOne(a => a.Pet).WithMany(p => p.Appointments)
                .HasForeignKey(a => a.PetId).OnDelete(DeleteBehavior.Cascade);

            // Randevusu olan hizmet / hekim / klinik silinemez (geçmiş kayıtlar ve ciro raporu korunur)
            e.HasOne(a => a.Service).WithMany(s => s.Appointments)
                .HasForeignKey(a => a.ServiceId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(a => a.Veterinarian).WithMany(v => v.Appointments)
                .HasForeignKey(a => a.VeterinarianId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(a => a.Clinic).WithMany(c => c.Appointments)
                .HasForeignKey(a => a.ClinicId).OnDelete(DeleteBehavior.Restrict);

            e.Property(a => a.Price).HasConversion<double>();
            // Enum metin olarak saklanır: veritabanında "Bekliyor", "Onaylandi" ... okunabilir
            e.Property(a => a.Status).HasConversion<string>().HasMaxLength(20);

            // Çakışma kontrolü sorgusu (hekim + zaman aralığı) için indeks
            e.HasIndex(a => new { a.VeterinarianId, a.StartTime });
        });

        // ---- Muayene notu (randevu ile 1-1) ----
        builder.Entity<ExaminationNote>(e =>
        {
            e.HasOne(n => n.Appointment).WithOne(a => a.ExaminationNote)
                .HasForeignKey<ExaminationNote>(n => n.AppointmentId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(n => n.AppointmentId).IsUnique();
            e.Property(n => n.MeasuredWeightKg).HasConversion<double?>();
        });

        // ---- API / MCP erişim anahtarı ----
        builder.Entity<ApiToken>(e =>
        {
            e.HasOne(t => t.User).WithMany(u => u.ApiTokens)
                .HasForeignKey(t => t.UserId).OnDelete(DeleteBehavior.Cascade);
            // Gelen anahtarın özeti ile hızlı ve tekil arama
            e.HasIndex(t => t.TokenHash).IsUnique();
        });
    }
}

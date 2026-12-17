using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VetClinic.Models.Entities;

namespace VetClinic.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Clinic> Clinics => Set<Clinic>();
    public DbSet<ClinicWorkingHour> ClinicWorkingHours => Set<ClinicWorkingHour>();
    public DbSet<Service> Services => Set<Service>();
    public DbSet<Specialty> Specialties => Set<Specialty>();
    public DbSet<Veterinarian> Veterinarians => Set<Veterinarian>();
    public DbSet<VetAvailability> VetAvailabilities => Set<VetAvailability>();
    public DbSet<Pet> Pets => Set<Pet>();
    public DbSet<PetPhoto> PetPhotos => Set<PetPhoto>();
    public DbSet<VaccinationRecord> VaccinationRecords => Set<VaccinationRecord>();
    public DbSet<Appointment> Appointments => Set<Appointment>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder); // Identity tabloları için zorunlu

        // SQLite decimal türünde SUM/ORDER BY yapamaz; para ve kilo alanlarını double olarak saklıyoruz.
        builder.Entity<Service>().Property(s => s.Price).HasConversion<double>();
        builder.Entity<Appointment>().Property(a => a.Price).HasConversion<double>();
        builder.Entity<Pet>().Property(p => p.WeightKg).HasConversion<double>();

        builder.Entity<Service>().HasIndex(s => s.Name).IsUnique();
        builder.Entity<Specialty>().HasIndex(s => s.Name).IsUnique();

        // Kullanıcı 1 — 0..1 Veteriner profili
        builder.Entity<Veterinarian>()
            .HasOne(v => v.User)
            .WithOne(u => u.VeterinarianProfile)
            .HasForeignKey<Veterinarian>(v => v.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // Çoka-çok ilişkiler: EF Core ara tabloları kendisi oluşturur
        builder.Entity<Veterinarian>()
            .HasMany(v => v.Specialties)
            .WithMany(s => s.Veterinarians)
            .UsingEntity(j => j.ToTable("VeterinarianSpecialties"));

        builder.Entity<Veterinarian>()
            .HasMany(v => v.Services)
            .WithMany(s => s.Veterinarians)
            .UsingEntity(j => j.ToTable("VeterinarianServices"));

        builder.Entity<Pet>()
            .HasOne(p => p.Owner)
            .WithMany(u => u.Pets)
            .HasForeignKey(p => p.OwnerId)
            .OnDelete(DeleteBehavior.Cascade);

        // Geçmiş randevusu olan hekim veya hizmet yanlışlıkla silinemesin
        builder.Entity<Appointment>()
            .HasOne(a => a.Veterinarian)
            .WithMany(v => v.Appointments)
            .HasForeignKey(a => a.VeterinarianId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Appointment>()
            .HasOne(a => a.Service)
            .WithMany(s => s.Appointments)
            .HasForeignKey(a => a.ServiceId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Appointment>()
            .HasOne(a => a.Pet)
            .WithMany(p => p.Appointments)
            .HasForeignKey(a => a.PetId)
            .OnDelete(DeleteBehavior.Cascade);

        // Çakışma sorguları hekim + başlangıç saatine göre yapılacak
        builder.Entity<Appointment>().HasIndex(a => new { a.VeterinarianId, a.StartTime });
    }
}

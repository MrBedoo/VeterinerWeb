using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VetCare.Models.Entities;

namespace VetCare.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Clinic> Clinics => Set<Clinic>();
    public DbSet<ClinicWorkingHour> ClinicWorkingHours => Set<ClinicWorkingHour>();
    public DbSet<Service> Services => Set<Service>();
    public DbSet<Veterinarian> Veterinarians => Set<Veterinarian>();
    public DbSet<Specialty> Specialties => Set<Specialty>();
    public DbSet<VeterinarianSpecialty> VeterinarianSpecialties => Set<VeterinarianSpecialty>();
    public DbSet<VeterinarianService> VeterinarianServices => Set<VeterinarianService>();
    public DbSet<VeterinarianAvailability> VeterinarianAvailabilities => Set<VeterinarianAvailability>();
    public DbSet<Pet> Pets => Set<Pet>();
    public DbSet<VaccinationRecord> VaccinationRecords => Set<VaccinationRecord>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<ExaminationNote> ExaminationNotes => Set<ExaminationNote>();
    public DbSet<McpAccessToken> McpAccessTokens => Set<McpAccessToken>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Clinic>().HasIndex(x => x.Name).IsUnique();
        builder.Entity<ClinicWorkingHour>()
            .HasIndex(x => new { x.ClinicId, x.DayOfWeek }).IsUnique();
        builder.Entity<Service>().HasIndex(x => new { x.ClinicId, x.Name }).IsUnique();
        builder.Entity<Service>().Property(x => x.Price)
            .HasConversion(value => (long)Math.Round(value * 100m), value => value / 100m);
        builder.Entity<Veterinarian>().HasIndex(x => x.UserId).IsUnique();
        builder.Entity<Specialty>().HasIndex(x => x.Name).IsUnique();

        builder.Entity<VeterinarianSpecialty>()
            .HasKey(x => new { x.VeterinarianId, x.SpecialtyId });
        builder.Entity<VeterinarianSpecialty>()
            .HasOne(x => x.Veterinarian).WithMany(x => x.VeterinarianSpecialties)
            .HasForeignKey(x => x.VeterinarianId).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<VeterinarianSpecialty>()
            .HasOne(x => x.Specialty).WithMany(x => x.VeterinarianSpecialties)
            .HasForeignKey(x => x.SpecialtyId).OnDelete(DeleteBehavior.Cascade);

        builder.Entity<VeterinarianService>()
            .HasKey(x => new { x.VeterinarianId, x.ServiceId });
        builder.Entity<VeterinarianService>()
            .HasOne(x => x.Veterinarian).WithMany(x => x.VeterinarianServices)
            .HasForeignKey(x => x.VeterinarianId).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<VeterinarianService>()
            .HasOne(x => x.Service).WithMany(x => x.VeterinarianServices)
            .HasForeignKey(x => x.ServiceId).OnDelete(DeleteBehavior.Cascade);

        builder.Entity<VeterinarianAvailability>()
            .HasIndex(x => new { x.VeterinarianId, x.DayOfWeek });
        builder.Entity<Pet>().Property(x => x.WeightKg)
            .HasConversion(value => value.HasValue ? (int?)Math.Round(value.Value * 1000m) : null,
                value => value.HasValue ? (decimal?)(value.Value / 1000m) : null);
        builder.Entity<VaccinationRecord>()
            .HasOne(x => x.Pet).WithMany(x => x.VaccinationRecords)
            .HasForeignKey(x => x.PetId).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<VaccinationRecord>()
            .HasOne(x => x.Veterinarian).WithMany()
            .HasForeignKey(x => x.VeterinarianId).OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Appointment>().Property(x => x.Price)
            .HasConversion(value => (long)Math.Round(value * 100m), value => value / 100m);
        builder.Entity<Appointment>()
            .HasOne(x => x.Pet).WithMany(x => x.Appointments)
            .HasForeignKey(x => x.PetId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Appointment>()
            .HasOne(x => x.Veterinarian).WithMany(x => x.Appointments)
            .HasForeignKey(x => x.VeterinarianId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Appointment>()
            .HasOne(x => x.Service).WithMany(x => x.Appointments)
            .HasForeignKey(x => x.ServiceId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ExaminationNote>()
            .HasIndex(x => x.AppointmentId).IsUnique();
        builder.Entity<ExaminationNote>()
            .HasOne(x => x.Appointment).WithOne(x => x.ExaminationNote)
            .HasForeignKey<ExaminationNote>(x => x.AppointmentId).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<McpAccessToken>()
            .HasIndex(x => x.TokenHash).IsUnique();
        builder.Entity<McpAccessToken>()
            .HasOne(x => x.User).WithMany()
            .HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

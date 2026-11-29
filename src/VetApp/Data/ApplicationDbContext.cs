using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VetApp.Entities;

namespace VetApp.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Clinic> Clinics => Set<Clinic>();
    public DbSet<ClinicWorkingHour> ClinicWorkingHours => Set<ClinicWorkingHour>();
    public DbSet<Specialty> Specialties => Set<Specialty>();
    public DbSet<ClinicServiceItem> ClinicServices => Set<ClinicServiceItem>();
    public DbSet<VeterinarianProfile> VeterinarianProfiles => Set<VeterinarianProfile>();
    public DbSet<VeterinarianAvailability> VeterinarianAvailabilities => Set<VeterinarianAvailability>();
    public DbSet<Pet> Pets => Set<Pet>();
    public DbSet<VaccinationRecord> VaccinationRecords => Set<VaccinationRecord>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<PersonalAccessToken> PersonalAccessTokens => Set<PersonalAccessToken>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>(entity =>
        {
            entity.Property(u => u.FullName).IsRequired().HasMaxLength(100);
            entity.Property(u => u.ProfilePhotoPath).HasMaxLength(300);
        });

        builder.Entity<PersonalAccessToken>(entity =>
        {
            entity.Property(t => t.Name).IsRequired().HasMaxLength(100);
            entity.Property(t => t.TokenHash).IsRequired().HasMaxLength(64);
            entity.Property(t => t.TokenPrefix).IsRequired().HasMaxLength(16);

            entity.HasIndex(t => t.TokenHash).IsUnique();

            entity.HasOne(t => t.User)
                .WithMany(u => u.PersonalAccessTokens)
                .HasForeignKey(t => t.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Clinic>(entity =>
        {
            entity.Property(c => c.Name).IsRequired().HasMaxLength(150);
            entity.Property(c => c.Description).HasMaxLength(1000);
            entity.Property(c => c.Address).IsRequired().HasMaxLength(300);
            entity.Property(c => c.Phone).IsRequired().HasMaxLength(30);
            entity.Property(c => c.Email).IsRequired().HasMaxLength(150);
        });

        builder.Entity<ClinicWorkingHour>(entity =>
        {
            entity.HasIndex(h => new { h.ClinicId, h.DayOfWeek }).IsUnique();

            entity.HasOne(h => h.Clinic)
                .WithMany(c => c.WorkingHours)
                .HasForeignKey(h => h.ClinicId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Specialty>(entity =>
        {
            entity.Property(s => s.Name).IsRequired().HasMaxLength(100);
            entity.HasIndex(s => s.Name).IsUnique();
        });

        builder.Entity<ClinicServiceItem>(entity =>
        {
            entity.Property(s => s.Name).IsRequired().HasMaxLength(120);
            entity.Property(s => s.Description).HasMaxLength(500);
            entity.Property(s => s.Price).HasPrecision(10, 2);
        });

        builder.Entity<VeterinarianProfile>(entity =>
        {
            entity.Property(v => v.Bio).HasMaxLength(1500);
            entity.HasIndex(v => v.UserId).IsUnique();

            entity.HasOne(v => v.User)
                .WithOne(u => u.VeterinarianProfile)
                .HasForeignKey<VeterinarianProfile>(v => v.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasMany(v => v.Specialties)
                .WithMany(s => s.Veterinarians)
                .UsingEntity(j => j.ToTable("VeterinarianSpecialties"));

            entity.HasMany(v => v.Services)
                .WithMany(s => s.Veterinarians)
                .UsingEntity(j => j.ToTable("VeterinarianServices"));
        });

        builder.Entity<VeterinarianAvailability>(entity =>
        {
            entity.HasIndex(a => new { a.VeterinarianProfileId, a.DayOfWeek }).IsUnique();

            entity.HasOne(a => a.VeterinarianProfile)
                .WithMany(v => v.Availabilities)
                .HasForeignKey(a => a.VeterinarianProfileId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Pet>(entity =>
        {
            entity.Property(p => p.Name).IsRequired().HasMaxLength(100);
            entity.Property(p => p.Species).IsRequired().HasMaxLength(60);
            entity.Property(p => p.Breed).IsRequired().HasMaxLength(80);
            entity.Property(p => p.WeightKg).HasPrecision(5, 2);
            entity.Property(p => p.PhotoPath).HasMaxLength(300);

            entity.HasOne(p => p.Owner)
                .WithMany(u => u.Pets)
                .HasForeignKey(p => p.OwnerId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<VaccinationRecord>(entity =>
        {
            entity.Property(v => v.VaccineName).IsRequired().HasMaxLength(150);
            entity.Property(v => v.Notes).HasMaxLength(500);

            entity.HasIndex(v => new { v.PetId, v.NextDueDate });

            entity.HasOne(v => v.Pet)
                .WithMany(p => p.VaccinationRecords)
                .HasForeignKey(v => v.PetId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(v => v.RecordedByUser)
                .WithMany()
                .HasForeignKey(v => v.RecordedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Appointment>(entity =>
        {
            entity.Property(a => a.PriceAtBooking).HasPrecision(10, 2);
            entity.Property(a => a.OwnerNotes).HasMaxLength(500);
            entity.Property(a => a.ExaminationNotes).HasMaxLength(2000);
            entity.Property(a => a.StatusReason).HasMaxLength(500);

            entity.HasIndex(a => new { a.VeterinarianProfileId, a.AppointmentDate, a.Status });
            entity.HasIndex(a => new { a.OwnerId, a.AppointmentDate });
            entity.HasIndex(a => new { a.PetId, a.AppointmentDate });

            entity.HasOne(a => a.Pet)
                .WithMany(p => p.Appointments)
                .HasForeignKey(a => a.PetId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(a => a.Owner)
                .WithMany(u => u.Appointments)
                .HasForeignKey(a => a.OwnerId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(a => a.VeterinarianProfile)
                .WithMany(v => v.Appointments)
                .HasForeignKey(a => a.VeterinarianProfileId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(a => a.Service)
                .WithMany(s => s.Appointments)
                .HasForeignKey(a => a.ServiceId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}

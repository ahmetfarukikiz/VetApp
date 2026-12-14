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
    public DbSet<Species> Species => Set<Species>();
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

        builder.Entity<PersonalAccessToken>(entity =>
        {
            entity.HasIndex(t => t.TokenHash).IsUnique();

            entity.HasOne(t => t.User)
                .WithMany(u => u.PersonalAccessTokens)
                .HasForeignKey(t => t.UserId)
                .OnDelete(DeleteBehavior.Cascade);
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
            entity.HasIndex(s => s.Name).IsUnique();
        });

        builder.Entity<Species>(entity =>
        {
            entity.HasIndex(s => s.Name).IsUnique();
        });

        builder.Entity<ClinicServiceItem>(entity =>
        {
            entity.HasMany(s => s.TargetSpecies)
                .WithMany(sp => sp.Services)
                .UsingEntity(j => j.ToTable("ServiceSpecies"));
        });

        builder.Entity<VeterinarianProfile>(entity =>
        {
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
            entity.HasOne(p => p.Owner)
                .WithMany(u => u.Pets)
                .HasForeignKey(p => p.OwnerId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(p => p.Species)
                .WithMany(s => s.Pets)
                .HasForeignKey(p => p.SpeciesId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<VaccinationRecord>(entity =>
        {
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

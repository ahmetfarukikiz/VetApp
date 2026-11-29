using VetApp.Enums;

namespace VetApp.Entities;

public class Appointment
{
    public int Id { get; set; }

    public int PetId { get; set; }
    public Pet Pet { get; set; } = null!;

    public string OwnerId { get; set; } = string.Empty;
    public ApplicationUser Owner { get; set; } = null!;

    public int VeterinarianProfileId { get; set; }
    public VeterinarianProfile VeterinarianProfile { get; set; } = null!;

    public int ServiceId { get; set; }
    public ClinicServiceItem Service { get; set; } = null!;

    public DateOnly AppointmentDate { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }

    public int DurationMinutesAtBooking { get; set; }
    public decimal PriceAtBooking { get; set; }

    public AppointmentStatus Status { get; set; } = AppointmentStatus.Pending;
    public string? OwnerNotes { get; set; }
    public string? ExaminationNotes { get; set; }
    public string? StatusReason { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; set; }
}

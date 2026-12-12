using System.ComponentModel.DataAnnotations;

namespace VetApp.Entities;

public class VeterinarianProfile
{
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;

    [MaxLength(1500)]
    public string? Bio { get; set; }

    public ICollection<Specialty> Specialties { get; set; } = new List<Specialty>();
    public ICollection<ClinicServiceItem> Services { get; set; } = new List<ClinicServiceItem>();
    public ICollection<VeterinarianAvailability> Availabilities { get; set; } = new List<VeterinarianAvailability>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}

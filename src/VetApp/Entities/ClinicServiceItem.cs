using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace VetApp.Entities;

public class ClinicServiceItem
{
    public int Id { get; set; }

    [Required]
    [MaxLength(120)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Description { get; set; }

    public int DurationMinutes { get; set; }

    [Precision(10, 2)]
    public decimal Price { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<Species> TargetSpecies { get; set; } = new List<Species>();
    public ICollection<VeterinarianProfile> Veterinarians { get; set; } = new List<VeterinarianProfile>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}

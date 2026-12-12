using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace VetApp.Entities;

public class Pet
{
    public int Id { get; set; }

    [Required]
    public string OwnerId { get; set; } = string.Empty;
    public ApplicationUser Owner { get; set; } = null!;

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [MaxLength(60)]
    public string Species { get; set; } = string.Empty;

    [Required]
    [MaxLength(80)]
    public string Breed { get; set; } = string.Empty;

    public DateOnly BirthDate { get; set; }

    [Precision(5, 2)]
    public decimal WeightKg { get; set; }

    [MaxLength(300)]
    public string? PhotoPath { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<VaccinationRecord> VaccinationRecords { get; set; } = new List<VaccinationRecord>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}

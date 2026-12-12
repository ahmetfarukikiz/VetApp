using System.ComponentModel.DataAnnotations;

namespace VetApp.Entities;

public class VaccinationRecord
{
    public int Id { get; set; }

    public int PetId { get; set; }
    public Pet Pet { get; set; } = null!;

    [Required]
    [MaxLength(150)]
    public string VaccineName { get; set; } = string.Empty;

    public DateOnly AdministeredDate { get; set; }
    public DateOnly? NextDueDate { get; set; }

    [MaxLength(500)]
    public string? Notes { get; set; }

    public string? RecordedByUserId { get; set; }
    public ApplicationUser? RecordedByUser { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

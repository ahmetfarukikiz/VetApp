namespace VetApp.Entities;

public class Pet
{
    public int Id { get; set; }
    public string OwnerId { get; set; } = string.Empty;
    public ApplicationUser Owner { get; set; } = null!;

    public string Name { get; set; } = string.Empty;
    public string Species { get; set; } = string.Empty;
    public string Breed { get; set; } = string.Empty;
    public DateOnly BirthDate { get; set; }
    public decimal WeightKg { get; set; }
    public string? PhotoPath { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<VaccinationRecord> VaccinationRecords { get; set; } = new List<VaccinationRecord>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}

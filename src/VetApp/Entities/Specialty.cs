using System.ComponentModel.DataAnnotations;

namespace VetApp.Entities;

public class Specialty
{
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    public ICollection<VeterinarianProfile> Veterinarians { get; set; } = new List<VeterinarianProfile>();
}

using System.ComponentModel.DataAnnotations;

namespace VetApp.Entities;

public class Species
{
    public int Id { get; set; }

    [Required]
    [MaxLength(60)]
    public string Name { get; set; } = string.Empty;

    public ICollection<Pet> Pets { get; set; } = new List<Pet>();
    public ICollection<ClinicServiceItem> Services { get; set; } = new List<ClinicServiceItem>();
}

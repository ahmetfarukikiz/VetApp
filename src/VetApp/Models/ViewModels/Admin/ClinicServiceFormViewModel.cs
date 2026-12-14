using System.ComponentModel.DataAnnotations;

namespace VetApp.Models.ViewModels.Admin;

public record SpeciesCheckItem(int Id, string Name);

public class ClinicServiceFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hizmet adı zorunludur.")]
    [StringLength(120, MinimumLength = 2, ErrorMessage = "Hizmet adı 2 ile 120 karakter arasında olmalıdır.")]
    [Display(Name = "Hizmet Adı")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Açıklama en fazla 500 karakter olabilir.")]
    [Display(Name = "Açıklama")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Hizmet süresi zorunludur.")]
    [Range(5, 480, ErrorMessage = "Süre 5 ile 480 dakika arasında olmalıdır.")]
    [Display(Name = "Süre (Dakika)")]
    public int DurationMinutes { get; set; } = 30;

    [Required(ErrorMessage = "Hizmet ücreti zorunludur.")]
    [Range(typeof(decimal), "1", "1000000", ErrorMessage = "Ücret 1 TL ile 1.000.000 TL arasında olmalıdır.")]
    [Display(Name = "Ücret (₺)")]
    public decimal Price { get; set; }

    [Display(Name = "Hedef Hayvan Türleri")]
    public List<int> SelectedSpeciesIds { get; set; } = [];

    public List<SpeciesCheckItem> AllSpecies { get; set; } = [];
}

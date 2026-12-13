using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace VetApp.Models.ViewModels.Pets;

public record MemberAccountSummary(int ActivePetCount, int ActiveAppointmentCount);

public record PetListItemViewModel(
    int Id,
    string Name,
    string Species,
    string Breed,
    DateOnly BirthDate,
    decimal WeightKg,
    string? PhotoPath,
    int VaccinationCount,
    DateOnly? NextVaccinationDueDate,
    string? NextVaccineName,
    int ActiveAppointmentCount);

public record PetVaccinationItemViewModel(
    int Id,
    string VaccineName,
    DateOnly AdministeredDate,
    DateOnly? NextDueDate,
    string? Notes,
    string? RecordedByName);

public record PetDetailsViewModel(
    int Id,
    string Name,
    string Species,
    string Breed,
    DateOnly BirthDate,
    decimal WeightKg,
    string? PhotoPath,
    int TotalAppointmentCount,
    int ActiveAppointmentCount,
    List<PetVaccinationItemViewModel> Vaccinations);

public class PetFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Evcil hayvan adı zorunludur.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Ad en az 2, en fazla 100 karakter olmalıdır.")]
    [Display(Name = "Adı")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tür bilgisi zorunludur.")]
    [StringLength(60, MinimumLength = 2, ErrorMessage = "Tür en az 2, en fazla 60 karakter olmalıdır.")]
    [Display(Name = "Türü")]
    public string Species { get; set; } = string.Empty;

    [Required(ErrorMessage = "Irk bilgisi zorunludur.")]
    [StringLength(80, MinimumLength = 2, ErrorMessage = "Irk en az 2, en fazla 80 karakter olmalıdır.")]
    [Display(Name = "Irkı")]
    public string Breed { get; set; } = string.Empty;

    [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Doğum Tarihi")]
    public DateOnly BirthDate { get; set; } = DateOnly.FromDateTime(DateTime.Today.AddYears(-1));

    [Required(ErrorMessage = "Kilo bilgisi zorunludur.")]
    [Range(0.05, 250, ErrorMessage = "Kilo 0,05 kg ile 250 kg arasında olmalıdır.")]
    [Display(Name = "Kilo (kg)")]
    public decimal WeightKg { get; set; }

    [Display(Name = "Fotoğraf (İsteğe Bağlı)")]
    public IFormFile? Photo { get; set; }

    public string? ExistingPhotoPath { get; set; }

    [Display(Name = "Mevcut fotoğrafı kaldır")]
    public bool RemovePhoto { get; set; }
}

public static class PetDisplayHelper
{
    public static string FormatAge(DateOnly birthDate)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        if (birthDate > today)
            return "—";

        var years = today.Year - birthDate.Year;
        var months = today.Month - birthDate.Month;
        if (today.Day < birthDate.Day)
            months--;

        if (months < 0)
        {
            years--;
            months += 12;
        }

        if (years <= 0 && months <= 0)
            return "1 aydan küçük";

        if (years <= 0)
            return $"{months} aylık";

        return months > 0 ? $"{years} yaş {months} ay" : $"{years} yaşında";
    }
}

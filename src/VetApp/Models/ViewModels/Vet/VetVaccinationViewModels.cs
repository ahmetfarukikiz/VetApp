using System.ComponentModel.DataAnnotations;
using VetApp.Helpers;

namespace VetApp.Models.ViewModels.Vet;

public record VetSpeciesFilterOption(int Id, string Name);

public record VetPatientVaccinationOverviewItem(
    int PetId,
    string PetName,
    string SpeciesName,
    string Breed,
    DateOnly BirthDate,
    decimal WeightKg,
    string? PhotoPath,
    string OwnerName,
    string? OwnerPhone,
    int VaccinationCount,
    DateOnly? OverdueDueDate,
    string? OverdueVaccineName,
    DateOnly? UpcomingDueDate,
    string? UpcomingVaccineName);

public class VetPatientsIndexViewModel
{
    public string? Search { get; set; }
    public int? SpeciesId { get; set; }
    public string? DueFilter { get; set; }

    public int TotalActivePatients { get; set; }
    public int TotalVaccinationRecords { get; set; }
    public int UpcomingWithin30DaysCount { get; set; }
    public int OverdueCount { get; set; }

    public List<VetSpeciesFilterOption> SpeciesOptions { get; set; } = [];
    public List<VetPatientVaccinationOverviewItem> Patients { get; set; } = [];

    public bool HasActiveFilter =>
        !string.IsNullOrWhiteSpace(Search) || SpeciesId.HasValue || !string.IsNullOrWhiteSpace(DueFilter);
}

public record VetVaccinationRecordItem(
    int Id,
    string VaccineName,
    DateOnly AdministeredDate,
    DateOnly? NextDueDate,
    string? Notes,
    string? RecordedByName,
    DateTime CreatedAtUtc);

public record VetPetVaccinationsViewModel(
    int PetId,
    string PetName,
    string SpeciesName,
    string Breed,
    DateOnly BirthDate,
    decimal WeightKg,
    string? PhotoPath,
    bool PetIsActive,
    string OwnerName,
    string? OwnerPhone,
    List<VetVaccinationRecordItem> Records);

public class VaccinationFormViewModel
{
    public int Id { get; set; }
    public int PetId { get; set; }

    // Yalnızca form başlığında bilgi amaçlı gösterilir
    public string PetName { get; set; } = string.Empty;
    public string PetSpecies { get; set; } = string.Empty;
    public string OwnerName { get; set; } = string.Empty;
    public DateOnly PetBirthDate { get; set; }

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(150, MinimumLength = 2, ErrorMessage = "Aşı adı 2 ile 150 karakter arasında olmalıdır.")]
    [Display(Name = "Aşı Adı")]
    public string VaccineName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Uygulama tarihi zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Uygulama Tarihi")]
    public DateOnly AdministeredDate { get; set; } = ClinicTimeHelper.Today;

    [DataType(DataType.Date)]
    [Display(Name = "Sonraki Doz Tarihi (İsteğe Bağlı)")]
    public DateOnly? NextDueDate { get; set; }

    [StringLength(500, ErrorMessage = "Not alanı en fazla 500 karakter olabilir.")]
    [Display(Name = "Hekim Notu (İsteğe Bağlı)")]
    public string? Notes { get; set; }

    public int? ReturnAppointmentId { get; set; }
}

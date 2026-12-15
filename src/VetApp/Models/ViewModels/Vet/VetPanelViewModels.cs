using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using VetApp.Enums;
using VetApp.Helpers;

namespace VetApp.Models.ViewModels.Vet;

public class VetAvailabilitySlotInput
{
    public int Id { get; set; }
    public DayOfWeek DayOfWeek { get; set; }
    public string DayName { get; set; } = string.Empty;
    public bool IsAvailable { get; set; }
    public TimeOnly StartTime { get; set; } = new(9, 0);
    public TimeOnly EndTime { get; set; } = new(17, 0);

    public bool ClinicIsOpen { get; set; }
    public TimeOnly ClinicOpenTime { get; set; }
    public TimeOnly ClinicCloseTime { get; set; }
}

public class VetProfileUpdateViewModel
{
    [Required(ErrorMessage = "Telefon numarası zorunludur.")]
    [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
    [StringLength(25, MinimumLength = 10, ErrorMessage = "Telefon numarası en az 10 karakter olmalıdır.")]
    [Display(Name = "Telefon Numarası")]
    public string PhoneNumber { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessage = "Biyografi en fazla 1000 karakter olabilir.")]
    [Display(Name = "Biyografi")]
    public string? Bio { get; set; }

    [Display(Name = "Profil Fotoğrafı")]
    public IFormFile? Photo { get; set; }

    public string? ExistingPhotoPath { get; set; }

    [Display(Name = "Mevcut fotoğrafı kaldır")]
    public bool RemovePhoto { get; set; }

    public List<VetAvailabilitySlotInput> Availabilities { get; set; } = [];
}

public class VetChangePasswordViewModel
{
    [Required(ErrorMessage = "Mevcut şifrenizi girmelisiniz.")]
    [DataType(DataType.Password)]
    [Display(Name = "Mevcut Şifre")]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Yeni şifre zorunludur.")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Yeni şifreniz en az 6 karakter olmalıdır.")]
    [RegularExpression(PasswordPolicy.Pattern, ErrorMessage = PasswordPolicy.ErrorMessage)]
    [DataType(DataType.Password)]
    [Display(Name = "Yeni Şifre")]
    public string NewPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Yeni şifre tekrarı zorunludur.")]
    [DataType(DataType.Password)]
    [Compare(nameof(NewPassword), ErrorMessage = "Yeni şifreler birbiriyle eşleşmiyor.")]
    [Display(Name = "Yeni Şifre Tekrar")]
    public string ConfirmNewPassword { get; set; } = string.Empty;
}

public class VetProfilePageViewModel
{
    // Salt-okunur (yalnızca Admin değiştirebilir)
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public List<string> Specialties { get; set; } = [];
    public List<string> Services { get; set; } = [];

    // Veterinerin değiştirebildiği alanlar
    public VetProfileUpdateViewModel Profile { get; set; } = new();
    public VetChangePasswordViewModel ChangePassword { get; set; } = new();
}

public record VetAppointmentListItemViewModel(
    int Id,
    int PetId,
    string PetName,
    string PetSpecies,
    string PetBreed,
    string OwnerName,
    string? OwnerPhone,
    string ServiceName,
    DateOnly AppointmentDate,
    TimeOnly StartTime,
    TimeOnly EndTime,
    int DurationMinutes,
    decimal Price,
    AppointmentStatus Status,
    string? OwnerNotes,
    string? ExaminationNotes,
    string? StatusReason,
    DateTime CreatedAtUtc);

public record VetAppointmentsPageViewModel(
    List<VetAppointmentListItemViewModel> PendingAppointments,
    List<VetAppointmentListItemViewModel> ApprovedAppointments,
    List<VetAppointmentListItemViewModel> PastAppointments);

public record VetAppointmentVaccinationSummary(
    string VaccineName,
    DateOnly AdministeredDate,
    DateOnly? NextDueDate);

public record VetAppointmentDetailsViewModel(
    int Id,
    int PetId,
    string PetName,
    string PetSpecies,
    string PetBreed,
    DateOnly PetBirthDate,
    decimal PetWeightKg,
    string? PetPhotoPath,
    string OwnerName,
    string? OwnerPhone,
    string ServiceName,
    DateOnly AppointmentDate,
    TimeOnly StartTime,
    TimeOnly EndTime,
    int DurationMinutes,
    decimal Price,
    AppointmentStatus Status,
    string? OwnerNotes,
    string? ExaminationNotes,
    string? StatusReason,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc,
    List<VetAppointmentVaccinationSummary> PetVaccinations);

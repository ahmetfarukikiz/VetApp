using System.ComponentModel.DataAnnotations;
using VetApp.Helpers;

namespace VetApp.Models.ViewModels.Admin;

public record VeterinarianListItemViewModel(
    int ProfileId,
    string UserId,
    string FullName,
    string Email,
    string? PhoneNumber,
    string? ProfilePhotoPath,
    bool IsActive,
    List<string> Specialties,
    List<string> Services,
    int AppointmentCount);

public record SelectionOptionViewModel(int Id, string Name);

public class AvailabilityInputViewModel
{
    public int Id { get; set; }
    public DayOfWeek DayOfWeek { get; set; }
    public string DayName { get; set; } = string.Empty;
    public bool IsAvailable { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }

    public bool ClinicIsOpen { get; set; }
    public TimeOnly ClinicOpenTime { get; set; }
    public TimeOnly ClinicCloseTime { get; set; }
}

public class VeterinarianCreateViewModel
{
    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Ad soyad 3 ile 100 karakter arasında olmalıdır.")]
    [Display(Name = "Ad Soyad")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "E-posta adresi zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [Display(Name = "E-posta")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Telefon numarası zorunludur.")]
    [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
    [StringLength(25, MinimumLength = 10, ErrorMessage = "Telefon numarası en az 10 karakter olmalıdır.")]
    [Display(Name = "Telefon")]
    public string PhoneNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Başlangıç şifresi zorunludur.")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Şifre en az 6 karakter olmalıdır.")]
    [RegularExpression(PasswordPolicy.Pattern, ErrorMessage = PasswordPolicy.ErrorMessage)]
    [DataType(DataType.Password)]
    [Display(Name = "Başlangıç Şifresi")]
    public string Password { get; set; } = string.Empty;

    [StringLength(1500, ErrorMessage = "Biyografi en fazla 1500 karakter olabilir.")]
    [Display(Name = "Biyografi")]
    public string? Bio { get; set; }

    [Display(Name = "Profil Fotoğrafı")]
    public IFormFile? Photo { get; set; }

    public List<int> SelectedSpecialtyIds { get; set; } = [];
    public List<int> SelectedServiceIds { get; set; } = [];
    public List<AvailabilityInputViewModel> Availabilities { get; set; } = [];

    public List<SelectionOptionViewModel> AllSpecialties { get; set; } = [];
    public List<SelectionOptionViewModel> AllServices { get; set; } = [];
}

public class VeterinarianEditViewModel
{
    public int ProfileId { get; set; }
    public string UserId { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Ad soyad 3 ile 100 karakter arasında olmalıdır.")]
    [Display(Name = "Ad Soyad")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "E-posta adresi zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [Display(Name = "E-posta")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Telefon numarası zorunludur.")]
    [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
    [StringLength(25, MinimumLength = 10, ErrorMessage = "Telefon numarası en az 10 karakter olmalıdır.")]
    [Display(Name = "Telefon")]
    public string PhoneNumber { get; set; } = string.Empty;

    [Display(Name = "Hesap Aktif")]
    public bool IsActive { get; set; }

    [StringLength(1500, ErrorMessage = "Biyografi en fazla 1500 karakter olabilir.")]
    [Display(Name = "Biyografi")]
    public string? Bio { get; set; }

    public string? ExistingPhotoPath { get; set; }

    [Display(Name = "Yeni Profil Fotoğrafı")]
    public IFormFile? Photo { get; set; }

    [Display(Name = "Mevcut fotoğrafı kaldır")]
    public bool RemovePhoto { get; set; }

    public List<int> SelectedSpecialtyIds { get; set; } = [];
    public List<int> SelectedServiceIds { get; set; } = [];
    public List<AvailabilityInputViewModel> Availabilities { get; set; } = [];

    public List<SelectionOptionViewModel> AllSpecialties { get; set; } = [];
    public List<SelectionOptionViewModel> AllServices { get; set; } = [];
}

public class VeterinarianResetPasswordViewModel
{
    public int ProfileId { get; set; }

    [Required(ErrorMessage = "Yeni şifre zorunludur.")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Şifre en az 6 karakter olmalıdır.")]
    [RegularExpression(PasswordPolicy.Pattern, ErrorMessage = PasswordPolicy.ErrorMessage)]
    [DataType(DataType.Password)]
    [Display(Name = "Yeni Şifre")]
    public string NewPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre tekrarı zorunludur.")]
    [DataType(DataType.Password)]
    [Compare(nameof(NewPassword), ErrorMessage = "Şifreler eşleşmiyor.")]
    [Display(Name = "Yeni Şifre Tekrar")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

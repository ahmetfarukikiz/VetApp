namespace VetApp.Models.ViewModels.Home;

public class HomeIndexViewModel
{
    public string ClinicName { get; set; } = "İkizler Veteriner Kliniği";
    public string? ClinicDescription { get; set; }
    public string Address { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;

    public bool IsOpenNow { get; set; }
    public string TodayStatusText { get; set; } = string.Empty;
    public int SpecialtyCount { get; set; }

    public List<WorkingHourViewModel> WorkingHours { get; set; } = [];
    public List<ServiceCardViewModel> Services { get; set; } = [];
    public List<VetCardViewModel> Veterinarians { get; set; } = [];
}

public record WorkingHourViewModel(
    DayOfWeek DayOfWeek,
    string DayName,
    bool IsOpen,
    TimeOnly OpenTime,
    TimeOnly CloseTime,
    bool IsToday);

public record ServiceCardViewModel(
    int Id,
    string Name,
    string? Description,
    int DurationMinutes,
    decimal Price);

public record VetCardViewModel(
    int Id,
    string FullName,
    string? Bio,
    string? ProfilePhotoPath,
    List<string> Specialties,
    List<string> WorkingDaysShort);

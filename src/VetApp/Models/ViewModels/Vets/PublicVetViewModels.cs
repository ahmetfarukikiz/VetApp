using VetApp.Models.ViewModels.Admin;

namespace VetApp.Models.ViewModels.Vets;

public class VetDirectoryViewModel
{
    public string? Search { get; set; }
    public int? SpecialtyId { get; set; }
    public int? ServiceId { get; set; }
    public DayOfWeek? DayOfWeek { get; set; }
    public TimeOnly? Time { get; set; }

    public List<SelectionOptionViewModel> Specialties { get; set; } = [];
    public List<SelectionOptionViewModel> Services { get; set; } = [];
    public List<PublicVetCardViewModel> Veterinarians { get; set; } = [];

    public bool HasActiveFilter =>
        !string.IsNullOrWhiteSpace(Search) ||
        SpecialtyId.HasValue ||
        ServiceId.HasValue ||
        DayOfWeek.HasValue ||
        Time.HasValue;
}

public record PublicVetCardViewModel(
    int ProfileId,
    string FullName,
    string? Bio,
    string? ProfilePhotoPath,
    List<string> Specialties,
    List<string> ServiceNames,
    List<VetDayScheduleViewModel> WorkingDays);

public record VetDayScheduleViewModel(
    DayOfWeek DayOfWeek,
    string DayName,
    string ShortDayName,
    bool IsAvailable,
    TimeOnly StartTime,
    TimeOnly EndTime);

public record VetServiceInfoViewModel(
    int Id,
    string Name,
    string? Description,
    int DurationMinutes,
    decimal Price);

public class PublicVetDetailsViewModel
{
    public int ProfileId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public string? Bio { get; set; }
    public string? ProfilePhotoPath { get; set; }

    public List<string> Specialties { get; set; } = [];
    public List<VetServiceInfoViewModel> Services { get; set; } = [];
    public List<VetDayScheduleViewModel> WeeklySchedule { get; set; } = [];
}

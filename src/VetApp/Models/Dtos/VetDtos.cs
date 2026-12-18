namespace VetApp.Models.Dtos;

public record ApiErrorResponse(string Error);

public record VetWorkingDayDto(
    DayOfWeek DayOfWeek,
    string DayName,
    string StartTime,
    string EndTime);

public record VetApiItemDto(
    int Id,
    string FullName,
    string? Bio,
    List<string> Specialties,
    List<string> Services,
    List<VetWorkingDayDto> WorkingDays);

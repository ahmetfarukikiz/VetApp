namespace VetApp.Models.ViewModels.Admin;

public record ClinicServiceListItemViewModel(
    int Id,
    string Name,
    string? Description,
    int DurationMinutes,
    decimal Price,
    bool IsActive,
    int AppointmentCount,
    int VeterinarianCount,
    List<string> TargetSpeciesNames);

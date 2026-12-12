namespace VetApp.Models.ViewModels.Admin;

public record MemberListItemViewModel(
    string UserId,
    string FullName,
    string Email,
    string? PhoneNumber,
    bool IsActive,
    DateTime CreatedAtUtc,
    int PetCount,
    int AppointmentCount);

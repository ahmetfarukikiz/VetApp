using VetApp.Enums;

namespace VetApp.Models.ViewModels.Admin;

public record ServiceRevenueSummary(
    int ServiceId,
    string ServiceName,
    int CompletedCount,
    decimal NetRevenue,
    decimal RevenueSharePercent);

public record VeterinarianRevenueSummary(
    int VeterinarianProfileId,
    string VeterinarianName,
    bool IsActive,
    int CompletedCount,
    int UpcomingActiveCount,
    int NoShowCount,
    decimal NetRevenue);

public class RevenueReportViewModel
{
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }

    public decimal TotalNetRevenue { get; set; }
    public int CompletedAppointmentCount { get; set; }
    public decimal AverageAppointmentRevenue =>
        CompletedAppointmentCount > 0 ? TotalNetRevenue / CompletedAppointmentCount : 0m;
    public int NoShowCount { get; set; }
    public int CancelledOrRejectedCount { get; set; }

    public List<ServiceRevenueSummary> ByService { get; set; } = [];
    public List<VeterinarianRevenueSummary> ByVeterinarian { get; set; } = [];
}

public record AdminVetFilterOption(int ProfileId, string FullName, bool IsActive);

public record AdminAppointmentListItemViewModel(
    int Id,
    int PetId,
    string PetName,
    string PetSpecies,
    string OwnerName,
    string? OwnerPhone,
    int VeterinarianProfileId,
    string VeterinarianName,
    string ServiceName,
    DateOnly AppointmentDate,
    TimeOnly StartTime,
    TimeOnly EndTime,
    int DurationMinutes,
    decimal Price,
    AppointmentStatus Status,
    string? OwnerNotes,
    string? ExaminationNotes,
    string? StatusReason);

public class AdminAppointmentsIndexViewModel
{
    public AppointmentStatus? Status { get; set; }
    public int? VeterinarianProfileId { get; set; }
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public string? Search { get; set; }

    public int TotalCount { get; set; }
    public int PendingCount { get; set; }
    public int ApprovedCount { get; set; }
    public int CompletedCount { get; set; }

    public List<AdminVetFilterOption> Veterinarians { get; set; } = [];
    public List<AdminAppointmentListItemViewModel> Appointments { get; set; } = [];

    public bool HasActiveFilter =>
        Status.HasValue || VeterinarianProfileId.HasValue || FromDate.HasValue || ToDate.HasValue || !string.IsNullOrWhiteSpace(Search);
}

public record AdminAppointmentDetailsViewModel(
    int Id,
    int PetId,
    string PetName,
    string PetSpecies,
    string PetBreed,
    string OwnerName,
    string? OwnerEmail,
    string? OwnerPhone,
    int VeterinarianProfileId,
    string VeterinarianName,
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
    DateTime? UpdatedAtUtc);

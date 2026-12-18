namespace VetApp.Models.Dtos;

public record ServiceRevenueDto(
    int ServiceId,
    string ServiceName,
    int CompletedCount,
    decimal NetRevenue,
    decimal RevenueSharePercent);

public record VetRevenueDto(
    int VeterinarianProfileId,
    string VeterinarianName,
    bool IsActive,
    int CompletedCount,
    int UpcomingActiveCount,
    int NoShowCount,
    decimal NetRevenue);

public record RevenueReportDto(
    DateOnly? FromDate,
    DateOnly? ToDate,
    decimal TotalNetRevenue,
    int CompletedAppointmentCount,
    decimal AverageAppointmentRevenue,
    int NoShowCount,
    int CancelledOrRejectedCount,
    List<ServiceRevenueDto> ByService,
    List<VetRevenueDto> ByVeterinarian);

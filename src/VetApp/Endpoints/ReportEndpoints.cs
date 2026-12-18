using Microsoft.AspNetCore.Http.HttpResults;
using VetApp.Enums;
using VetApp.Models.Dtos;
using VetApp.Services;

namespace VetApp.Endpoints;

public static class ReportEndpoints
{
    public static IEndpointRouteBuilder MapReportEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/reports")
            .WithTags("Reports");

        group.MapGet("/revenue", async Task<Results<Ok<RevenueReportDto>, BadRequest<ApiErrorResponse>>> (
            ReportService reportService,
            DateOnly? from = null,
            DateOnly? to = null) =>
        {
            if (from.HasValue && to.HasValue && from > to)
                return TypedResults.BadRequest(new ApiErrorResponse("Başlangıç tarihi bitiş tarihinden sonra olamaz."));

            var report = await reportService.GetRevenueReportAsync(from, to);

            var dto = new RevenueReportDto(
                report.FromDate,
                report.ToDate,
                report.TotalNetRevenue,
                report.CompletedAppointmentCount,
                report.AverageAppointmentRevenue,
                report.NoShowCount,
                report.CancelledOrRejectedCount,
                report.ByService
                    .Select(s => new ServiceRevenueDto(
                        s.ServiceId,
                        s.ServiceName,
                        s.CompletedCount,
                        s.NetRevenue,
                        s.RevenueSharePercent))
                    .ToList(),
                report.ByVeterinarian
                    .Select(v => new VetRevenueDto(
                        v.VeterinarianProfileId,
                        v.VeterinarianName,
                        v.IsActive,
                        v.CompletedCount,
                        v.UpcomingActiveCount,
                        v.NoShowCount,
                        v.NetRevenue))
                    .ToList());

            return TypedResults.Ok(dto);
        })
        .RequireAuthorization(policy => policy.RequireRole(Roles.Admin))
        .WithName("GetRevenueReport")
        .WithSummary("Hizmet ve veteriner bazlı tamamlanmış randevu sayısı ile Net Ciro raporunu döner")
        .WithDescription("Yalnızca Admin rolü erişebilir. İsteğe bağlı from ve to tarih parametreleriyle filtrelenebilir.");

        return app;
    }
}

using Microsoft.EntityFrameworkCore;
using VetApp.Data;
using VetApp.Enums;
using VetApp.Helpers;
using VetApp.Models.ViewModels.Admin;

namespace VetApp.Services;

public class ReportService
{
    private readonly ApplicationDbContext _db;

    public ReportService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<RevenueReportViewModel> GetRevenueReportAsync(
        DateOnly? fromDate = null,
        DateOnly? toDate = null)
    {
        var today = ClinicTimeHelper.Today;
        var currentTime = ClinicTimeHelper.CurrentTime;

        var query = _db.Appointments.AsNoTracking();

        if (fromDate.HasValue)
            query = query.Where(a => a.AppointmentDate >= fromDate.Value);

        if (toDate.HasValue)
            query = query.Where(a => a.AppointmentDate <= toDate.Value);

        var completedRows = await query
            .Where(a => a.Status == AppointmentStatus.Completed)
            .Select(a => new
            {
                a.ServiceId,
                ServiceName = a.Service.Name,
                a.VeterinarianProfileId,
                a.PriceAtBooking
            })
            .ToListAsync();

        var totalNetRevenue = completedRows.Sum(r => r.PriceAtBooking);
        var completedCount = completedRows.Count;

        var byService = completedRows
            .GroupBy(r => new { r.ServiceId, r.ServiceName })
            .Select(g =>
            {
                var revenue = g.Sum(x => x.PriceAtBooking);
                var share = totalNetRevenue > 0
                    ? Math.Round(revenue / totalNetRevenue * 100m, 1)
                    : 0m;

                return new ServiceRevenueSummary(
                    g.Key.ServiceId,
                    g.Key.ServiceName,
                    g.Count(),
                    revenue,
                    share);
            })
            .OrderByDescending(s => s.NetRevenue)
            .ThenBy(s => s.ServiceName)
            .ToList();

        var noShowCount = await query.CountAsync(a => a.Status == AppointmentStatus.NoShow);
        var cancelledOrRejectedCount = await query.CountAsync(a =>
            a.Status == AppointmentStatus.Cancelled || a.Status == AppointmentStatus.Rejected);

        var vetAppointments = await query
            .Select(a => new
            {
                a.VeterinarianProfileId,
                a.Status,
                a.AppointmentDate,
                a.StartTime,
                a.EndTime,
                a.PriceAtBooking
            })
            .ToListAsync();

        var vets = await _db.VeterinarianProfiles
            .AsNoTracking()
            .OrderByDescending(v => v.User.IsActive)
            .ThenBy(v => v.User.FullName)
            .Select(v => new
            {
                v.Id,
                v.User.FullName,
                v.User.IsActive
            })
            .ToListAsync();

        var byVeterinarian = vets
            .Select(v =>
            {
                var rows = vetAppointments.Where(a => a.VeterinarianProfileId == v.Id).ToList();
                var vetCompleted = rows.Where(a => a.Status == AppointmentStatus.Completed).ToList();
                var vetUpcoming = rows.Count(a =>
                    (a.Status == AppointmentStatus.Pending &&
                     !AppointmentStatusHelper.HasStarted(a.AppointmentDate, a.StartTime, today, currentTime)) ||
                    (a.Status == AppointmentStatus.Approved &&
                     !AppointmentStatusHelper.HasEnded(a.AppointmentDate, a.EndTime, today, currentTime)));
                var vetNoShow = rows.Count(a => a.Status == AppointmentStatus.NoShow);

                return new VeterinarianRevenueSummary(
                    v.Id,
                    v.FullName,
                    v.IsActive,
                    vetCompleted.Count,
                    vetUpcoming,
                    vetNoShow,
                    vetCompleted.Sum(a => a.PriceAtBooking));
            })
            .OrderByDescending(v => v.NetRevenue)
            .ThenByDescending(v => v.CompletedCount)
            .ThenBy(v => v.VeterinarianName)
            .ToList();

        return new RevenueReportViewModel
        {
            FromDate = fromDate,
            ToDate = toDate,
            TotalNetRevenue = totalNetRevenue,
            CompletedAppointmentCount = completedCount,
            NoShowCount = noShowCount,
            CancelledOrRejectedCount = cancelledOrRejectedCount,
            ByService = byService,
            ByVeterinarian = byVeterinarian
        };
    }
}

using Microsoft.EntityFrameworkCore;
using VetApp.Data;
using VetApp.Enums;
using VetApp.Helpers;
using VetApp.Models.ViewModels.Admin;

namespace VetApp.Services;

public class ClinicSettingsService
{
    private readonly ApplicationDbContext _db;

    public ClinicSettingsService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<AdminDashboardViewModel> GetAdminSummaryAsync()
    {
        var clinicName = await _db.Clinics
            .AsNoTracking()
            .OrderBy(c => c.Id)
            .Select(c => c.Name)
            .FirstOrDefaultAsync() ?? "İkizler Veteriner Kliniği";

        var today = ClinicTimeHelper.Today;
        var currentTime = ClinicTimeHelper.CurrentTime;

        var activeServices = await _db.ClinicServices.AsNoTracking().CountAsync(s => s.IsActive);
        var passiveServices = await _db.ClinicServices.AsNoTracking().CountAsync(s => !s.IsActive);
        var activeVets = await _db.VeterinarianProfiles.AsNoTracking().CountAsync(v => v.User.IsActive);
        var pendingAppointments = await _db.Appointments.AsNoTracking().CountAsync(a =>
            a.Status == AppointmentStatus.Pending &&
            (a.AppointmentDate > today || (a.AppointmentDate == today && a.StartTime > currentTime)));

        var memberRoleId = await _db.Roles
            .AsNoTracking()
            .Where(r => r.Name == Roles.Member)
            .Select(r => r.Id)
            .FirstOrDefaultAsync();

        var activeMembers = memberRoleId is null
            ? 0
            : await _db.UserRoles
                .AsNoTracking()
                .Where(ur => ur.RoleId == memberRoleId)
                .Join(_db.Users.Where(u => u.IsActive), ur => ur.UserId, u => u.Id, (ur, u) => u.Id)
                .CountAsync();

        return new AdminDashboardViewModel
        {
            ClinicName = clinicName,
            ActiveServiceCount = activeServices,
            PassiveServiceCount = passiveServices,
            ActiveVeterinarianCount = activeVets,
            ActiveMemberCount = activeMembers,
            PendingAppointmentCount = pendingAppointments
        };
    }

    public async Task<ClinicEditViewModel?> GetClinicForEditAsync()
    {
        var clinic = await _db.Clinics
            .AsNoTracking()
            .Include(c => c.WorkingHours)
            .OrderBy(c => c.Id)
            .FirstOrDefaultAsync();

        if (clinic is null)
            return null;

        return new ClinicEditViewModel
        {
            Id = clinic.Id,
            Name = clinic.Name,
            Description = clinic.Description,
            Address = clinic.Address,
            Phone = clinic.Phone,
            Email = clinic.Email,
            WorkingHours = clinic.WorkingHours
                .OrderBy(h => TurkishDayHelper.GetMondayFirstOrder(h.DayOfWeek))
                .Select(h => new WorkingHourInputViewModel
                {
                    Id = h.Id,
                    DayOfWeek = h.DayOfWeek,
                    DayName = TurkishDayHelper.GetDayName(h.DayOfWeek),
                    IsOpen = h.IsOpen,
                    OpenTime = h.OpenTime,
                    CloseTime = h.CloseTime
                })
                .ToList()
        };
    }

    public async Task<ServiceResult> UpdateClinicAsync(ClinicEditViewModel model)
    {
        foreach (var hour in model.WorkingHours)
        {
            if (hour.IsOpen && hour.OpenTime >= hour.CloseTime)
            {
                var dayName = TurkishDayHelper.GetDayName(hour.DayOfWeek);
                return ServiceResult.Fail($"{dayName} için açılış saati kapanış saatinden önce olmalıdır.");
            }
        }

        var clinic = await _db.Clinics
            .Include(c => c.WorkingHours)
            .OrderBy(c => c.Id)
            .FirstOrDefaultAsync(c => c.Id == model.Id);

        if (clinic is null)
            return ServiceResult.Fail("Klinik kaydı bulunamadı.");

        clinic.Name = model.Name.Trim();
        clinic.Description = model.Description?.Trim();
        clinic.Address = model.Address.Trim();
        clinic.Phone = model.Phone.Trim();
        clinic.Email = model.Email.Trim();

        foreach (var input in model.WorkingHours)
        {
            var existingHour = clinic.WorkingHours.FirstOrDefault(h => h.Id == input.Id);
            if (existingHour is null)
                continue;

            existingHour.IsOpen = input.IsOpen;
            existingHour.OpenTime = input.OpenTime;
            existingHour.CloseTime = input.CloseTime;
        }

        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }
}

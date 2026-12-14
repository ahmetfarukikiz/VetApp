using Microsoft.EntityFrameworkCore;
using VetApp.Data;
using VetApp.Helpers;
using VetApp.Models.ViewModels.Home;

namespace VetApp.Services;

public class HomeService
{
    private readonly ApplicationDbContext _db;

    public HomeService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<HomeIndexViewModel> GetHomePageDataAsync()
    {
        var clinic = await _db.Clinics
            .AsNoTracking()
            .Include(c => c.WorkingHours)
            .OrderBy(c => c.Id)
            .FirstOrDefaultAsync();

        var services = await _db.ClinicServices
            .AsNoTracking()
            .Where(s => s.IsActive)
            .OrderBy(s => s.Name)
            .Select(s => new ServiceCardViewModel(
                s.Id,
                s.Name,
                s.Description,
                s.DurationMinutes,
                s.Price))
            .ToListAsync();

        var vetsRaw = await _db.VeterinarianProfiles
            .AsNoTracking()
            .AsSplitQuery()
            .Where(v => v.User.IsActive)
            .Include(v => v.User)
            .Include(v => v.Specialties)
            .Include(v => v.Availabilities)
            .OrderBy(v => v.User.FullName)
            .ToListAsync();

        var vets = vetsRaw.Select(v => new VetCardViewModel(
            v.Id,
            v.User.FullName,
            v.Bio,
            v.User.ProfilePhotoPath,
            v.Specialties.OrderBy(s => s.Name).Select(s => s.Name).ToList(),
            v.Availabilities
                .Where(a => a.IsAvailable)
                .OrderBy(a => TurkishDayHelper.GetMondayFirstOrder(a.DayOfWeek))
                .Select(a => TurkishDayHelper.GetShortDayName(a.DayOfWeek))
                .ToList()
        )).ToList();

        var specialtyCount = await _db.Specialties.AsNoTracking().CountAsync();

        var now = ClinicTimeHelper.Now;
        var today = now.DayOfWeek;
        var currentTime = TimeOnly.FromDateTime(now);

        var workingHours = clinic?.WorkingHours
            .OrderBy(h => TurkishDayHelper.GetMondayFirstOrder(h.DayOfWeek))
            .Select(h => new WorkingHourViewModel(
                h.DayOfWeek,
                TurkishDayHelper.GetDayName(h.DayOfWeek),
                h.IsOpen,
                h.OpenTime,
                h.CloseTime,
                h.DayOfWeek == today))
            .ToList() ?? [];

        var todaySchedule = workingHours.FirstOrDefault(h => h.IsToday);
        var isOpenNow = todaySchedule is not null
            && todaySchedule.IsOpen
            && currentTime >= todaySchedule.OpenTime
            && currentTime < todaySchedule.CloseTime;

        string todayStatusText;
        if (todaySchedule is null || !todaySchedule.IsOpen)
        {
            todayStatusText = $"Bugün ({TurkishDayHelper.GetDayName(today)}) Kapalı";
        }
        else if (isOpenNow)
        {
            todayStatusText = $"Şu An Açık · {todaySchedule.OpenTime:HH\\:mm} - {todaySchedule.CloseTime:HH\\:mm}";
        }
        else
        {
            todayStatusText = $"Şu An Kapalı · Bugün {todaySchedule.OpenTime:HH\\:mm} - {todaySchedule.CloseTime:HH\\:mm}";
        }

        return new HomeIndexViewModel
        {
            ClinicName = clinic?.Name ?? "İkizler Veteriner Kliniği",
            ClinicDescription = clinic?.Description,
            Address = clinic?.Address ?? string.Empty,
            Phone = clinic?.Phone ?? string.Empty,
            Email = clinic?.Email ?? string.Empty,
            IsOpenNow = isOpenNow,
            TodayStatusText = todayStatusText,
            SpecialtyCount = specialtyCount,
            WorkingHours = workingHours,
            Services = services,
            Veterinarians = vets
        };
    }
}

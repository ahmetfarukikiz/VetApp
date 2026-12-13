using Microsoft.EntityFrameworkCore;
using VetApp.Data;
using VetApp.Helpers;
using VetApp.Models.ViewModels.Admin;
using VetApp.Models.ViewModels.Vets;

namespace VetApp.Services;

public class PublicVetService
{
    private readonly ApplicationDbContext _db;

    public PublicVetService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<List<PublicVetCardViewModel>> SearchVetsAsync(
        string? search = null,
        int? specialtyId = null,
        int? serviceId = null,
        DayOfWeek? dayOfWeek = null,
        TimeOnly? time = null)
    {
        var query = _db.VeterinarianProfiles
            .AsNoTracking()
            .AsSplitQuery()
            .Where(v => v.User.IsActive);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim()}%";
            query = query.Where(v => EF.Functions.ILike(v.User.FullName, pattern));
        }

        if (specialtyId.HasValue)
        {
            query = query.Where(v => v.Specialties.Any(s => s.Id == specialtyId.Value));
        }

        if (serviceId.HasValue)
        {
            query = query.Where(v => v.Services.Any(s => s.Id == serviceId.Value && s.IsActive));
        }

        if (dayOfWeek.HasValue && time.HasValue)
        {
            query = query.Where(v => v.Availabilities.Any(a =>
                a.IsAvailable &&
                a.DayOfWeek == dayOfWeek.Value &&
                a.StartTime <= time.Value &&
                a.EndTime > time.Value));
        }
        else if (dayOfWeek.HasValue)
        {
            query = query.Where(v => v.Availabilities.Any(a =>
                a.IsAvailable &&
                a.DayOfWeek == dayOfWeek.Value));
        }
        else if (time.HasValue)
        {
            query = query.Where(v => v.Availabilities.Any(a =>
                a.IsAvailable &&
                a.StartTime <= time.Value &&
                a.EndTime > time.Value));
        }

        var profiles = await query
            .Include(v => v.User)
            .Include(v => v.Specialties)
            .Include(v => v.Services.Where(s => s.IsActive))
            .Include(v => v.Availabilities)
            .OrderBy(v => v.User.FullName)
            .ToListAsync();

        return profiles.Select(v => new PublicVetCardViewModel(
            v.Id,
            v.User.FullName,
            v.Bio,
            v.User.ProfilePhotoPath,
            v.Specialties.OrderBy(s => s.Name).Select(s => s.Name).ToList(),
            v.Services.OrderBy(s => s.Name).Select(s => s.Name).ToList(),
            v.Availabilities
                .Where(a => a.IsAvailable)
                .OrderBy(a => TurkishDayHelper.GetMondayFirstOrder(a.DayOfWeek))
                .Select(a => new VetDayScheduleViewModel(
                    a.DayOfWeek,
                    TurkishDayHelper.GetDayName(a.DayOfWeek),
                    TurkishDayHelper.GetShortDayName(a.DayOfWeek),
                    a.IsAvailable,
                    a.StartTime,
                    a.EndTime))
                .ToList()
        )).ToList();
    }

    public async Task<VetDirectoryViewModel> BuildDirectoryAsync(
        string? search = null,
        int? specialtyId = null,
        int? serviceId = null,
        DayOfWeek? dayOfWeek = null,
        TimeOnly? time = null)
    {
        var specialties = await _db.Specialties
            .AsNoTracking()
            .OrderBy(s => s.Name)
            .Select(s => new SelectionOptionViewModel(s.Id, s.Name))
            .ToListAsync();

        var services = await _db.ClinicServices
            .AsNoTracking()
            .Where(s => s.IsActive)
            .OrderBy(s => s.Name)
            .Select(s => new SelectionOptionViewModel(s.Id, s.Name))
            .ToListAsync();

        var vets = await SearchVetsAsync(search, specialtyId, serviceId, dayOfWeek, time);

        return new VetDirectoryViewModel
        {
            Search = search?.Trim(),
            SpecialtyId = specialtyId,
            ServiceId = serviceId,
            DayOfWeek = dayOfWeek,
            Time = time,
            Specialties = specialties,
            Services = services,
            Veterinarians = vets
        };
    }

    public async Task<PublicVetDetailsViewModel?> GetVetDetailsAsync(int profileId)
    {
        var profile = await _db.VeterinarianProfiles
            .AsNoTracking()
            .AsSplitQuery()
            .Where(v => v.Id == profileId && v.User.IsActive)
            .Include(v => v.User)
            .Include(v => v.Specialties)
            .Include(v => v.Services.Where(s => s.IsActive))
            .Include(v => v.Availabilities)
            .FirstOrDefaultAsync();

        if (profile is null)
            return null;

        return new PublicVetDetailsViewModel
        {
            ProfileId = profile.Id,
            FullName = profile.User.FullName,
            PhoneNumber = profile.User.PhoneNumber,
            Bio = profile.Bio,
            ProfilePhotoPath = profile.User.ProfilePhotoPath,
            Specialties = profile.Specialties.OrderBy(s => s.Name).Select(s => s.Name).ToList(),
            Services = profile.Services
                .OrderBy(s => s.Name)
                .Select(s => new VetServiceInfoViewModel(
                    s.Id,
                    s.Name,
                    s.Description,
                    s.DurationMinutes,
                    s.Price))
                .ToList(),
            WeeklySchedule = profile.Availabilities
                .OrderBy(a => TurkishDayHelper.GetMondayFirstOrder(a.DayOfWeek))
                .Select(a => new VetDayScheduleViewModel(
                    a.DayOfWeek,
                    TurkishDayHelper.GetDayName(a.DayOfWeek),
                    TurkishDayHelper.GetShortDayName(a.DayOfWeek),
                    a.IsAvailable,
                    a.StartTime,
                    a.EndTime))
                .ToList()
        };
    }
}

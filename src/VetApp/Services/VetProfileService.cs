using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetApp.Data;
using VetApp.Entities;
using VetApp.Helpers;
using VetApp.Models.ViewModels.Vet;

namespace VetApp.Services;

public class VetProfileService
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly FileUploadService _fileUploadService;

    public VetProfileService(
        ApplicationDbContext db,
        UserManager<ApplicationUser> userManager,
        FileUploadService fileUploadService)
    {
        _db = db;
        _userManager = userManager;
        _fileUploadService = fileUploadService;
    }

    public async Task<VetProfilePageViewModel?> BuildProfilePageAsync(
        string vetUserId,
        VetProfileUpdateViewModel? profileOverride = null,
        VetChangePasswordViewModel? passwordOverride = null)
    {
        var profile = await _db.VeterinarianProfiles
            .AsNoTracking()
            .AsSplitQuery()
            .Include(v => v.User)
            .Include(v => v.Specialties)
            .Include(v => v.Services.Where(s => s.IsActive))
            .Include(v => v.Availabilities)
            .Where(v => v.UserId == vetUserId && v.User.IsActive)
            .OrderBy(v => v.Id)
            .FirstOrDefaultAsync();

        if (profile is null)
            return null;

        var clinicHours = await _db.ClinicWorkingHours
            .AsNoTracking()
            .ToDictionaryAsync(h => h.DayOfWeek);

        VetProfileUpdateViewModel editModel;
        if (profileOverride is not null)
        {
            editModel = profileOverride;
            editModel.ExistingPhotoPath = profile.User.ProfilePhotoPath;
            HydrateClinicHoursMetadata(editModel.Availabilities, clinicHours);
        }
        else
        {
            var availabilities = Enum.GetValues<DayOfWeek>()
                .OrderBy(TurkishDayHelper.GetMondayFirstOrder)
                .Select(day =>
                {
                    var existing = profile.Availabilities.FirstOrDefault(a => a.DayOfWeek == day);
                    clinicHours.TryGetValue(day, out var clinicDay);

                    return new VetAvailabilitySlotInput
                    {
                        Id = existing?.Id ?? 0,
                        DayOfWeek = day,
                        DayName = TurkishDayHelper.GetDayName(day),
                        IsAvailable = existing?.IsAvailable ?? false,
                        StartTime = existing?.StartTime ?? clinicDay?.OpenTime ?? new TimeOnly(9, 0),
                        EndTime = existing?.EndTime ?? clinicDay?.CloseTime ?? new TimeOnly(17, 0),
                        ClinicIsOpen = clinicDay?.IsOpen ?? false,
                        ClinicOpenTime = clinicDay?.OpenTime ?? new TimeOnly(9, 0),
                        ClinicCloseTime = clinicDay?.CloseTime ?? new TimeOnly(17, 0)
                    };
                })
                .ToList();

            editModel = new VetProfileUpdateViewModel
            {
                PhoneNumber = profile.User.PhoneNumber ?? string.Empty,
                Bio = profile.Bio,
                ExistingPhotoPath = profile.User.ProfilePhotoPath,
                Availabilities = availabilities
            };
        }

        return new VetProfilePageViewModel
        {
            FullName = profile.User.FullName,
            Email = profile.User.Email ?? string.Empty,
            Specialties = profile.Specialties.OrderBy(s => s.Name).Select(s => s.Name).ToList(),
            Services = profile.Services.OrderBy(s => s.Name).Select(s => s.Name).ToList(),
            Profile = editModel,
            ChangePassword = passwordOverride ?? new VetChangePasswordViewModel()
        };
    }

    public async Task<ServiceResult> UpdateProfileAsync(string vetUserId, VetProfileUpdateViewModel model)
    {
        var availabilityCheck = await ValidateAvailabilitiesAgainstClinicAsync(model.Availabilities);
        if (!availabilityCheck.Succeeded)
            return availabilityCheck;

        var profile = await _db.VeterinarianProfiles
            .Include(v => v.User)
            .Include(v => v.Availabilities)
            .Where(v => v.UserId == vetUserId && v.User.IsActive)
            .OrderBy(v => v.Id)
            .FirstOrDefaultAsync();

        if (profile is null)
            return ServiceResult.Fail("Veteriner profili bulunamadı.");

        string? newlyUploadedPhotoPath = null;
        var oldPhotoPath = profile.User.ProfilePhotoPath;

        if (model.Photo is { Length: > 0 })
        {
            var uploadResult = await _fileUploadService.UploadImageAsync(model.Photo, "vets");
            if (!uploadResult.Succeeded)
                return ServiceResult.Fail(uploadResult.ErrorMessage!);

            newlyUploadedPhotoPath = uploadResult.Data;
            profile.User.ProfilePhotoPath = newlyUploadedPhotoPath;
        }
        else if (model.RemovePhoto)
        {
            profile.User.ProfilePhotoPath = null;
        }

        // Veteriner yalnızca izinli alanları (Telefon, Fotoğraf, Biyografi, Müsaitlik) güncelleyebilir;
        // Ad Soyad, E-posta, Aktiflik, Uzmanlık ve Hizmetlere kesinlikle dokunulmaz.
        profile.User.PhoneNumber = model.PhoneNumber.Trim();

        var userUpdateResult = await _userManager.UpdateAsync(profile.User);
        if (!userUpdateResult.Succeeded)
        {
            _fileUploadService.DeleteImage(newlyUploadedPhotoPath);
            var error = string.Join(" ", userUpdateResult.Errors.Select(IdentityErrorTranslator.Translate));
            return ServiceResult.Fail(error);
        }

        profile.Bio = string.IsNullOrWhiteSpace(model.Bio) ? null : model.Bio.Trim();

        foreach (var input in model.Availabilities)
        {
            var existing = profile.Availabilities.FirstOrDefault(a => a.DayOfWeek == input.DayOfWeek);
            if (existing is not null)
            {
                existing.IsAvailable = input.IsAvailable;
                existing.StartTime = input.StartTime;
                existing.EndTime = input.EndTime;
            }
            else
            {
                profile.Availabilities.Add(new VeterinarianAvailability
                {
                    DayOfWeek = input.DayOfWeek,
                    IsAvailable = input.IsAvailable,
                    StartTime = input.StartTime,
                    EndTime = input.EndTime
                });
            }
        }

        await _db.SaveChangesAsync();

        if (newlyUploadedPhotoPath is not null || model.RemovePhoto)
        {
            _fileUploadService.DeleteImage(oldPhotoPath);
        }

        return ServiceResult.Ok();
    }

    private static void HydrateClinicHoursMetadata(
        List<VetAvailabilitySlotInput> availabilities,
        Dictionary<DayOfWeek, ClinicWorkingHour> clinicHours)
    {
        foreach (var item in availabilities)
        {
            item.DayName = TurkishDayHelper.GetDayName(item.DayOfWeek);
            if (clinicHours.TryGetValue(item.DayOfWeek, out var clinicDay))
            {
                item.ClinicIsOpen = clinicDay.IsOpen;
                item.ClinicOpenTime = clinicDay.OpenTime;
                item.ClinicCloseTime = clinicDay.CloseTime;
            }
        }
    }

    private async Task<ServiceResult> ValidateAvailabilitiesAgainstClinicAsync(List<VetAvailabilitySlotInput> availabilities)
    {
        var clinicHours = await _db.ClinicWorkingHours
            .AsNoTracking()
            .ToDictionaryAsync(h => h.DayOfWeek);

        foreach (var slot in availabilities)
        {
            if (!slot.IsAvailable)
                continue;

            var dayName = TurkishDayHelper.GetDayName(slot.DayOfWeek);
            if (slot.StartTime >= slot.EndTime)
                return ServiceResult.Fail($"{dayName} için başlangıç saati bitiş saatinden önce olmalıdır.");

            if (clinicHours.TryGetValue(slot.DayOfWeek, out var clinicDay))
            {
                if (!clinicDay.IsOpen)
                    return ServiceResult.Fail($"Klinik {dayName} günü kapalı olduğu için müsaitlik tanımlanamaz.");

                if (slot.StartTime < clinicDay.OpenTime || slot.EndTime > clinicDay.CloseTime)
                    return ServiceResult.Fail(
                        $"{dayName} müsaitlik saatleri klinik çalışma saatleri ({clinicDay.OpenTime:HH\\:mm}–{clinicDay.CloseTime:HH\\:mm}) içinde olmalıdır.");
            }
        }

        return ServiceResult.Ok();
    }
}

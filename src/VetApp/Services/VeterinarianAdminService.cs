using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetApp.Data;
using VetApp.Entities;
using VetApp.Enums;
using VetApp.Helpers;
using VetApp.Models.ViewModels.Admin;

namespace VetApp.Services;

public class VeterinarianAdminService
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly FileUploadService _fileUploadService;
    private readonly UserDeactivationService _deactivationService;

    public VeterinarianAdminService(
        ApplicationDbContext db,
        UserManager<ApplicationUser> userManager,
        FileUploadService fileUploadService,
        UserDeactivationService deactivationService)
    {
        _db = db;
        _userManager = userManager;
        _fileUploadService = fileUploadService;
        _deactivationService = deactivationService;
    }

    public async Task<List<VeterinarianListItemViewModel>> GetAllAsync()
    {
        var profiles = await _db.VeterinarianProfiles
            .AsNoTracking()
            .AsSplitQuery()
            .Include(v => v.User)
            .Include(v => v.Specialties)
            .Include(v => v.Services)
            .Include(v => v.Appointments)
            .OrderByDescending(v => v.User.IsActive)
            .ThenBy(v => v.User.FullName)
            .ToListAsync();

        return profiles.Select(v => new VeterinarianListItemViewModel(
            v.Id,
            v.UserId,
            v.User.FullName,
            v.User.Email ?? string.Empty,
            v.User.PhoneNumber,
            v.User.ProfilePhotoPath,
            v.User.IsActive,
            v.Specialties.OrderBy(s => s.Name).Select(s => s.Name).ToList(),
            v.Services.Where(s => s.IsActive).OrderBy(s => s.Name).Select(s => s.Name).ToList(),
            v.Appointments.Count)).ToList();
    }

    public async Task<VeterinarianCreateViewModel> BuildCreateViewModelAsync()
    {
        var clinicHours = await GetOrderedClinicHoursAsync();
        var (specialties, services) = await GetOptionsAsync();

        return new VeterinarianCreateViewModel
        {
            AllSpecialties = specialties,
            AllServices = services,
            Availabilities = clinicHours.Select(h => new AvailabilityInputViewModel
            {
                DayOfWeek = h.DayOfWeek,
                DayName = TurkishDayHelper.GetDayName(h.DayOfWeek),
                IsAvailable = h.IsOpen,
                StartTime = h.OpenTime,
                EndTime = h.CloseTime,
                ClinicIsOpen = h.IsOpen,
                ClinicOpenTime = h.OpenTime,
                ClinicCloseTime = h.CloseTime
            }).ToList()
        };
    }

    public async Task PopulateFormOptionsAsync(VeterinarianCreateViewModel model)
    {
        var (specialties, services) = await GetOptionsAsync();
        model.AllSpecialties = specialties;
        model.AllServices = services;
        await HydrateClinicHoursMetadataAsync(model.Availabilities);
    }

    public async Task PopulateFormOptionsAsync(VeterinarianEditViewModel model)
    {
        var (specialties, services) = await GetOptionsAsync();
        model.AllSpecialties = specialties;
        model.AllServices = services;
        await HydrateClinicHoursMetadataAsync(model.Availabilities);
    }

    public async Task<ServiceResult> CreateAsync(VeterinarianCreateViewModel model)
    {
        var scheduleValidation = await ValidateAvailabilitiesAgainstClinicAsync(model.Availabilities);
        if (!scheduleValidation.Succeeded)
            return scheduleValidation;

        var email = model.Email.Trim();
        if (await _userManager.FindByEmailAsync(email) is not null)
            return ServiceResult.Fail("Bu e-posta adresi ile kayıtlı bir kullanıcı zaten mevcut.");

        string? uploadedPhotoPath = null;
        if (model.Photo is not null)
        {
            var uploadResult = await _fileUploadService.UploadImageAsync(model.Photo, "vets");
            if (!uploadResult.Succeeded)
                return ServiceResult.Fail(uploadResult.ErrorMessage!);

            uploadedPhotoPath = uploadResult.Data;
        }

        await using var transaction = await _db.Database.BeginTransactionAsync();
        try
        {
            var user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FullName = model.FullName.Trim(),
                PhoneNumber = model.PhoneNumber.Trim(),
                ProfilePhotoPath = uploadedPhotoPath,
                IsActive = true,
                CreatedAtUtc = DateTime.UtcNow
            };

            var createResult = await _userManager.CreateAsync(user, model.Password);
            if (!createResult.Succeeded)
            {
                await transaction.RollbackAsync();
                _fileUploadService.DeleteImage(uploadedPhotoPath);
                return ServiceResult.Fail(FormatIdentityErrors(createResult.Errors));
            }

            await _userManager.AddToRoleAsync(user, Roles.Veterinarian);

            var selectedSpecialties = await _db.Specialties
                .Where(s => model.SelectedSpecialtyIds.Contains(s.Id))
                .ToListAsync();

            var selectedServices = await _db.ClinicServices
                .Where(s => s.IsActive && model.SelectedServiceIds.Contains(s.Id))
                .ToListAsync();

            var profile = new VeterinarianProfile
            {
                UserId = user.Id,
                Bio = model.Bio?.Trim(),
                Specialties = selectedSpecialties,
                Services = selectedServices,
                Availabilities = model.Availabilities.Select(a => new VeterinarianAvailability
                {
                    DayOfWeek = a.DayOfWeek,
                    IsAvailable = a.IsAvailable,
                    StartTime = a.StartTime,
                    EndTime = a.EndTime
                }).ToList()
            };

            _db.VeterinarianProfiles.Add(profile);
            await _db.SaveChangesAsync();
            await transaction.CommitAsync();

            return ServiceResult.Ok();
        }
        catch
        {
            await transaction.RollbackAsync();
            _fileUploadService.DeleteImage(uploadedPhotoPath);
            throw;
        }
    }

    public async Task<VeterinarianEditViewModel?> GetForEditAsync(int profileId)
    {
        var profile = await _db.VeterinarianProfiles
            .AsNoTracking()
            .AsSplitQuery()
            .Include(v => v.User)
            .Include(v => v.Specialties)
            .Include(v => v.Services)
            .Include(v => v.Availabilities)
            .FirstOrDefaultAsync(v => v.Id == profileId);

        if (profile is null)
            return null;

        var clinicHours = await GetOrderedClinicHoursAsync();
        var (specialties, services) = await GetOptionsAsync();

        var availabilityList = clinicHours.Select(ch =>
        {
            var existing = profile.Availabilities.FirstOrDefault(a => a.DayOfWeek == ch.DayOfWeek);
            return new AvailabilityInputViewModel
            {
                Id = existing?.Id ?? 0,
                DayOfWeek = ch.DayOfWeek,
                DayName = TurkishDayHelper.GetDayName(ch.DayOfWeek),
                IsAvailable = existing?.IsAvailable ?? false,
                StartTime = existing?.StartTime ?? ch.OpenTime,
                EndTime = existing?.EndTime ?? ch.CloseTime,
                ClinicIsOpen = ch.IsOpen,
                ClinicOpenTime = ch.OpenTime,
                ClinicCloseTime = ch.CloseTime
            };
        }).ToList();

        return new VeterinarianEditViewModel
        {
            ProfileId = profile.Id,
            UserId = profile.UserId,
            FullName = profile.User.FullName,
            Email = profile.User.Email ?? string.Empty,
            PhoneNumber = profile.User.PhoneNumber ?? string.Empty,
            IsActive = profile.User.IsActive,
            Bio = profile.Bio,
            ExistingPhotoPath = profile.User.ProfilePhotoPath,
            SelectedSpecialtyIds = profile.Specialties.Select(s => s.Id).ToList(),
            SelectedServiceIds = profile.Services.Select(s => s.Id).ToList(),
            Availabilities = availabilityList,
            AllSpecialties = specialties,
            AllServices = services
        };
    }

    public async Task<ServiceResult> UpdateAsync(VeterinarianEditViewModel model)
    {
        var scheduleValidation = await ValidateAvailabilitiesAgainstClinicAsync(model.Availabilities);
        if (!scheduleValidation.Succeeded)
            return scheduleValidation;

        var profile = await _db.VeterinarianProfiles
            .Include(v => v.User)
            .Include(v => v.Specialties)
            .Include(v => v.Services)
            .Include(v => v.Availabilities)
            .FirstOrDefaultAsync(v => v.Id == model.ProfileId);

        if (profile is null)
            return ServiceResult.Fail("Veteriner kaydı bulunamadı.");

        var user = profile.User;
        var newEmail = model.Email.Trim();

        if (!string.Equals(user.Email, newEmail, StringComparison.OrdinalIgnoreCase))
        {
            var existingWithEmail = await _userManager.FindByEmailAsync(newEmail);
            if (existingWithEmail is not null && existingWithEmail.Id != user.Id)
                return ServiceResult.Fail("Bu e-posta adresi başka bir kullanıcı tarafından kullanılıyor.");
        }

        var oldPhotoPath = user.ProfilePhotoPath;
        string? newlyUploadedPhotoPath = null;

        if (model.Photo is not null)
        {
            var uploadResult = await _fileUploadService.UploadImageAsync(model.Photo, "vets");
            if (!uploadResult.Succeeded)
                return ServiceResult.Fail(uploadResult.ErrorMessage!);

            newlyUploadedPhotoPath = uploadResult.Data;
            user.ProfilePhotoPath = newlyUploadedPhotoPath;
        }
        else if (model.RemovePhoto)
        {
            user.ProfilePhotoPath = null;
        }

        var wasActive = user.IsActive;
        var isBecomingPassive = wasActive && !model.IsActive;

        user.FullName = model.FullName.Trim();
        user.PhoneNumber = model.PhoneNumber.Trim();
        user.Email = newEmail;
        user.UserName = newEmail;
        user.IsActive = model.IsActive;

        if (model.IsActive)
        {
            user.LockoutEnd = null;
        }
        else
        {
            user.LockoutEnabled = true;
            user.LockoutEnd = DateTimeOffset.MaxValue;
        }

        var userUpdateResult = await _userManager.UpdateAsync(user);
        if (!userUpdateResult.Succeeded)
        {
            _fileUploadService.DeleteImage(newlyUploadedPhotoPath);
            return ServiceResult.Fail(FormatIdentityErrors(userUpdateResult.Errors));
        }

        if (isBecomingPassive)
        {
            await _userManager.UpdateSecurityStampAsync(user);

            var today = ClinicTimeHelper.Today;
            var currentTime = ClinicTimeHelper.CurrentTime;
            var activeAppointments = await _db.Appointments
                .Where(a => a.VeterinarianProfileId == profile.Id &&
                            (a.Status == AppointmentStatus.Pending ||
                             (a.Status == AppointmentStatus.Approved &&
                              (a.AppointmentDate > today || (a.AppointmentDate == today && a.StartTime > currentTime)))))
                .ToListAsync();

            var nowUtc = DateTime.UtcNow;
            foreach (var appointment in activeAppointments)
            {
                appointment.Status = AppointmentStatus.Cancelled;
                appointment.StatusReason = "Veteriner hesabı pasife alındığı için otomatik iptal edildi.";
                appointment.UpdatedAtUtc = nowUtc;
            }
        }

        profile.Bio = model.Bio?.Trim();

        profile.Specialties.Clear();
        var updatedSpecialties = await _db.Specialties
            .Where(s => model.SelectedSpecialtyIds.Contains(s.Id))
            .ToListAsync();
        foreach (var specialty in updatedSpecialties)
            profile.Specialties.Add(specialty);

        profile.Services.Clear();
        var updatedServices = await _db.ClinicServices
            .Where(s => s.IsActive && model.SelectedServiceIds.Contains(s.Id))
            .ToListAsync();
        foreach (var service in updatedServices)
            profile.Services.Add(service);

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

    public async Task<ServiceResult> ResetPasswordAsync(VeterinarianResetPasswordViewModel model)
    {
        var profile = await _db.VeterinarianProfiles
            .Include(v => v.User)
            .FirstOrDefaultAsync(v => v.Id == model.ProfileId);

        if (profile is null)
            return ServiceResult.Fail("Veteriner kaydı bulunamadı.");

        var resetToken = await _userManager.GeneratePasswordResetTokenAsync(profile.User);
        var result = await _userManager.ResetPasswordAsync(profile.User, resetToken, model.NewPassword);

        if (!result.Succeeded)
            return ServiceResult.Fail(FormatIdentityErrors(result.Errors));

        await _userManager.UpdateSecurityStampAsync(profile.User);
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> DeleteAsync(int profileId)
    {
        var userId = await _db.VeterinarianProfiles
            .Where(v => v.Id == profileId)
            .Select(v => v.UserId)
            .FirstOrDefaultAsync();

        if (userId is null)
            return ServiceResult.Fail("Veteriner kaydı bulunamadı.");

        return await _deactivationService.DeactivateUserAsync(
            userId,
            "Veteriner hesabı yönetici tarafından silindiği için randevu otomatik iptal edildi.");
    }

    private async Task<List<ClinicWorkingHour>> GetOrderedClinicHoursAsync()
    {
        var hours = await _db.ClinicWorkingHours
            .AsNoTracking()
            .ToListAsync();

        return hours
            .OrderBy(h => TurkishDayHelper.GetMondayFirstOrder(h.DayOfWeek))
            .ToList();
    }

    private async Task<(List<SelectionOptionViewModel> Specialties, List<SelectionOptionViewModel> Services)> GetOptionsAsync()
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

        return (specialties, services);
    }

    private async Task HydrateClinicHoursMetadataAsync(List<AvailabilityInputViewModel> availabilities)
    {
        var clinicHours = await _db.ClinicWorkingHours
            .AsNoTracking()
            .ToDictionaryAsync(h => h.DayOfWeek);

        foreach (var item in availabilities)
        {
            item.DayName = TurkishDayHelper.GetDayName(item.DayOfWeek);
            if (clinicHours.TryGetValue(item.DayOfWeek, out var ch))
            {
                item.ClinicIsOpen = ch.IsOpen;
                item.ClinicOpenTime = ch.OpenTime;
                item.ClinicCloseTime = ch.CloseTime;
            }
        }
    }

    private async Task<ServiceResult> ValidateAvailabilitiesAgainstClinicAsync(List<AvailabilityInputViewModel> availabilities)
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
                    return ServiceResult.Fail($"Klinik {dayName} günü kapalı olduğu için veteriner müsait işaretlenemez.");

                if (slot.StartTime < clinicDay.OpenTime || slot.EndTime > clinicDay.CloseTime)
                    return ServiceResult.Fail(
                        $"{dayName} müsaitlik saatleri klinik çalışma saatleri ({clinicDay.OpenTime:HH\\:mm} - {clinicDay.CloseTime:HH\\:mm}) içinde olmalıdır.");
            }
        }

        return ServiceResult.Ok();
    }

    private static string FormatIdentityErrors(IEnumerable<IdentityError> errors) =>
        string.Join(" ", errors.Select(e => e.Code switch
        {
            "PasswordTooShort" => "Şifre en az 6 karakter olmalıdır.",
            "PasswordRequiresDigit" => "Şifre en az bir rakam içermelidir.",
            "PasswordRequiresLower" => "Şifre en az bir küçük harf içermelidir.",
            "DuplicateEmail" or "DuplicateUserName" => "Bu e-posta adresi zaten kullanılmaktadır.",
            _ => e.Description
        }));
}

using Microsoft.EntityFrameworkCore;
using VetApp.Data;
using VetApp.Entities;
using VetApp.Enums;
using VetApp.Helpers;
using VetApp.Models.ViewModels.Pets;

namespace VetApp.Services;

public class PetService
{
    private readonly ApplicationDbContext _db;
    private readonly FileUploadService _fileUpload;

    public PetService(ApplicationDbContext db, FileUploadService fileUpload)
    {
        _db = db;
        _fileUpload = fileUpload;
    }

    public async Task<PetFormViewModel> BuildCreateFormAsync()
    {
        return new PetFormViewModel
        {
            AvailableSpecies = await GetSpeciesOptionsAsync()
        };
    }

    public async Task PopulateSpeciesOptionsAsync(PetFormViewModel model)
    {
        model.AvailableSpecies = await GetSpeciesOptionsAsync();
    }

    public async Task<MemberAccountSummary> GetMemberSummaryAsync(string ownerId)
    {
        var today = ClinicTimeHelper.Today;
        var currentTime = ClinicTimeHelper.CurrentTime;

        var activePetCount = await _db.Pets
            .AsNoTracking()
            .CountAsync(p => p.OwnerId == ownerId && p.IsActive);

        var activeAppointmentCount = await _db.Appointments
            .AsNoTracking()
            .CountAsync(a =>
                a.OwnerId == ownerId &&
                ((a.Status == AppointmentStatus.Pending &&
                  (a.AppointmentDate > today || (a.AppointmentDate == today && a.StartTime > currentTime))) ||
                 (a.Status == AppointmentStatus.Approved &&
                  (a.AppointmentDate > today || (a.AppointmentDate == today && a.EndTime > currentTime)))));

        return new MemberAccountSummary(activePetCount, activeAppointmentCount);
    }

    public async Task<List<PetListItemViewModel>> GetMemberPetsAsync(string ownerId)
    {
        var today = ClinicTimeHelper.Today;
        var currentTime = ClinicTimeHelper.CurrentTime;

        var rows = await _db.Pets
            .AsNoTracking()
            .Where(p => p.OwnerId == ownerId && p.IsActive)
            .OrderBy(p => p.Name)
            .ThenBy(p => p.Id)
            .Select(p => new
            {
                p.Id,
                p.Name,
                SpeciesName = p.Species.Name,
                p.Breed,
                p.BirthDate,
                p.WeightKg,
                p.PhotoPath,
                VaccinationCount = p.VaccinationRecords.Count,
                NextVaccination = p.VaccinationRecords
                    .Where(v => v.NextDueDate != null && v.NextDueDate >= today)
                    .OrderBy(v => v.NextDueDate)
                    .ThenBy(v => v.Id)
                    .Select(v => new { v.NextDueDate, v.VaccineName })
                    .FirstOrDefault(),
                ActiveAppointmentCount = p.Appointments.Count(a =>
                    (a.Status == AppointmentStatus.Pending &&
                     (a.AppointmentDate > today || (a.AppointmentDate == today && a.StartTime > currentTime))) ||
                    (a.Status == AppointmentStatus.Approved &&
                     (a.AppointmentDate > today || (a.AppointmentDate == today && a.EndTime > currentTime))))
            })
            .ToListAsync();

        return rows
            .Select(r => new PetListItemViewModel(
                r.Id,
                r.Name,
                r.SpeciesName,
                r.Breed,
                r.BirthDate,
                r.WeightKg,
                r.PhotoPath,
                r.VaccinationCount,
                r.NextVaccination?.NextDueDate,
                r.NextVaccination?.VaccineName,
                r.ActiveAppointmentCount))
            .ToList();
    }

    public async Task<PetDetailsViewModel?> GetPetDetailsAsync(int petId, string ownerId)
    {
        var today = ClinicTimeHelper.Today;
        var currentTime = ClinicTimeHelper.CurrentTime;

        return await _db.Pets
            .AsNoTracking()
            .Where(p => p.Id == petId && p.OwnerId == ownerId && p.IsActive)
            .OrderBy(p => p.Id)
            .Select(p => new PetDetailsViewModel(
                p.Id,
                p.Name,
                p.Species.Name,
                p.Breed,
                p.BirthDate,
                p.WeightKg,
                p.PhotoPath,
                p.Appointments.Count,
                p.Appointments.Count(a =>
                    (a.Status == AppointmentStatus.Pending &&
                     (a.AppointmentDate > today || (a.AppointmentDate == today && a.StartTime > currentTime))) ||
                    (a.Status == AppointmentStatus.Approved &&
                     (a.AppointmentDate > today || (a.AppointmentDate == today && a.EndTime > currentTime)))),
                p.VaccinationRecords
                    .OrderByDescending(v => v.AdministeredDate)
                    .ThenByDescending(v => v.Id)
                    .Select(v => new PetVaccinationItemViewModel(
                        v.Id,
                        v.VaccineName,
                        v.AdministeredDate,
                        v.NextDueDate,
                        v.Notes,
                        v.RecordedByUser != null ? v.RecordedByUser.FullName : null))
                    .ToList()))
            .FirstOrDefaultAsync();
    }

    public async Task<PetFormViewModel?> GetForEditAsync(int petId, string ownerId)
    {
        var model = await _db.Pets
            .AsNoTracking()
            .Where(p => p.Id == petId && p.OwnerId == ownerId && p.IsActive)
            .OrderBy(p => p.Id)
            .Select(p => new PetFormViewModel
            {
                Id = p.Id,
                Name = p.Name,
                SpeciesId = p.SpeciesId,
                Breed = p.Breed,
                BirthDate = p.BirthDate,
                WeightKg = p.WeightKg,
                ExistingPhotoPath = p.PhotoPath
            })
            .FirstOrDefaultAsync();

        if (model is null)
            return null;

        model.AvailableSpecies = await GetSpeciesOptionsAsync();
        return model;
    }

    public async Task<ServiceResult<int>> CreateAsync(string ownerId, PetFormViewModel model)
    {
        var validationError = await ValidatePetRulesAsync(model);
        if (validationError is not null)
            return ServiceResult<int>.Fail(validationError);

        string? uploadedPhotoPath = null;
        if (model.Photo is { Length: > 0 })
        {
            var uploadResult = await _fileUpload.UploadImageAsync(model.Photo, "pets");
            if (!uploadResult.Succeeded)
                return ServiceResult<int>.Fail(uploadResult.ErrorMessage!);

            uploadedPhotoPath = uploadResult.Data;
        }

        var pet = new Pet
        {
            OwnerId = ownerId,
            Name = model.Name.Trim(),
            SpeciesId = model.SpeciesId!.Value,
            Breed = model.Breed.Trim(),
            BirthDate = model.BirthDate,
            WeightKg = Math.Round(model.WeightKg, 2),
            PhotoPath = uploadedPhotoPath,
            IsActive = true
        };

        _db.Pets.Add(pet);
        await _db.SaveChangesAsync();

        return ServiceResult<int>.Ok(pet.Id);
    }

    public async Task<ServiceResult> UpdateAsync(string ownerId, PetFormViewModel model)
    {
        var pet = await _db.Pets
            .Where(p => p.Id == model.Id && p.OwnerId == ownerId && p.IsActive)
            .OrderBy(p => p.Id)
            .FirstOrDefaultAsync();

        if (pet is null)
            return ServiceResult.Fail("Evcil hayvan kaydı bulunamadı.");

        var validationError = await ValidatePetRulesAsync(model);
        if (validationError is not null)
            return ServiceResult.Fail(validationError);

        var previousPhotoPath = pet.PhotoPath;

        if (model.Photo is { Length: > 0 })
        {
            var uploadResult = await _fileUpload.UploadImageAsync(model.Photo, "pets");
            if (!uploadResult.Succeeded)
                return ServiceResult.Fail(uploadResult.ErrorMessage!);

            pet.PhotoPath = uploadResult.Data;
        }
        else if (model.RemovePhoto)
        {
            pet.PhotoPath = null;
        }

        pet.Name = model.Name.Trim();
        pet.SpeciesId = model.SpeciesId!.Value;
        pet.Breed = model.Breed.Trim();
        pet.BirthDate = model.BirthDate;
        pet.WeightKg = Math.Round(model.WeightKg, 2);

        await _db.SaveChangesAsync();

        if (previousPhotoPath != pet.PhotoPath)
        {
            _fileUpload.DeleteImage(previousPhotoPath);
        }

        return ServiceResult.Ok();
    }

    public async Task<ServiceResult<string>> DeleteAsync(int petId, string ownerId)
    {
        var pet = await _db.Pets
            .Where(p => p.Id == petId && p.OwnerId == ownerId && p.IsActive)
            .OrderBy(p => p.Id)
            .FirstOrDefaultAsync();

        if (pet is null)
            return ServiceResult<string>.Fail("Evcil hayvan kaydı bulunamadı.");

        var hasAppointments = await _db.Appointments.AnyAsync(a => a.PetId == petId);
        if (hasAppointments)
        {
            // Randevu geçmişi ve FK kısıtı (DeleteBehavior.Restrict) nedeniyle Soft Delete uygulanır.
            pet.IsActive = false;

            var today = ClinicTimeHelper.Today;
            var currentTime = ClinicTimeHelper.CurrentTime;
            var nowUtc = DateTime.UtcNow;

            // Geçmişte kalmış Approved randevular (hekimin Completed/NoShow kararı için) korunur;
            // yalnızca henüz başlamamış Approved ve tüm Pending randevular iptal edilir.
            var cancellableAppointments = await _db.Appointments
                .Where(a =>
                    a.PetId == petId &&
                    (a.Status == AppointmentStatus.Pending ||
                     (a.Status == AppointmentStatus.Approved &&
                      (a.AppointmentDate > today || (a.AppointmentDate == today && a.StartTime > currentTime)))))
                .ToListAsync();

            foreach (var appointment in cancellableAppointments)
            {
                appointment.Status = AppointmentStatus.Cancelled;
                appointment.StatusReason = "Evcil hayvan kaydı sahibi tarafından silindiği için randevu otomatik iptal edildi.";
                appointment.UpdatedAtUtc = nowUtc;
            }

            await _db.SaveChangesAsync();

            var message = cancellableAppointments.Count > 0
                ? $"'{pet.Name}' kaydı pasife alındı ve {cancellableAppointments.Count} aktif randevusu otomatik iptal edildi."
                : $"'{pet.Name}' kaydına ait geçmiş randevular korunduğu için pasife alındı.";

            return ServiceResult<string>.Ok(message);
        }

        var photoToDelete = pet.PhotoPath;
        _db.Pets.Remove(pet);
        await _db.SaveChangesAsync();

        _fileUpload.DeleteImage(photoToDelete);

        return ServiceResult<string>.Ok($"'{pet.Name}' kaydı kalıcı olarak silindi.");
    }

    private async Task<List<SpeciesOption>> GetSpeciesOptionsAsync()
    {
        return await _db.Species
            .AsNoTracking()
            .OrderBy(s => s.Id)
            .Select(s => new SpeciesOption(s.Id, s.Name))
            .ToListAsync();
    }

    private async Task<string?> ValidatePetRulesAsync(PetFormViewModel model)
    {
        if (!model.SpeciesId.HasValue || !await _db.Species.AnyAsync(s => s.Id == model.SpeciesId.Value))
            return "Lütfen geçerli bir hayvan türü seçiniz.";

        var today = ClinicTimeHelper.Today;
        if (model.BirthDate > today)
            return "Doğum tarihi bugünden ileri bir tarih olamaz.";

        if (model.BirthDate < today.AddYears(-60))
            return "Lütfen geçerli bir doğum tarihi giriniz.";

        if (model.WeightKg < 0.05m || model.WeightKg > 250m)
            return "Kilo 0,05 kg ile 250 kg arasında olmalıdır.";

        return null;
    }
}

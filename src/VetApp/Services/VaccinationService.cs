using Microsoft.EntityFrameworkCore;
using VetApp.Data;
using VetApp.Entities;
using VetApp.Helpers;
using VetApp.Models.Dtos;
using VetApp.Models.ViewModels.Vet;

namespace VetApp.Services;

public class VaccinationService
{
    private readonly ApplicationDbContext _db;

    public VaccinationService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<VetPatientsIndexViewModel> GetPatientsIndexAsync(
        string? search = null,
        int? speciesId = null,
        string? dueFilter = null)
    {
        var today = ClinicTimeHelper.Today;
        var soonThreshold = today.AddDays(30);

        var speciesOptions = await _db.Species
            .AsNoTracking()
            .OrderBy(s => s.Id)
            .Select(s => new VetSpeciesFilterOption(s.Id, s.Name))
            .ToListAsync();

        var totalActivePatients = await _db.Pets
            .AsNoTracking()
            .CountAsync(p => p.IsActive && p.Owner.IsActive);

        var totalVaccinationRecords = await _db.VaccinationRecords
            .AsNoTracking()
            .CountAsync(v => v.Pet.IsActive && v.Pet.Owner.IsActive);

        var upcomingCount = await _db.VaccinationRecords
            .AsNoTracking()
            .CountAsync(v =>
                v.Pet.IsActive &&
                v.Pet.Owner.IsActive &&
                v.NextDueDate != null &&
                v.NextDueDate >= today &&
                v.NextDueDate <= soonThreshold);

        var overdueCount = await _db.VaccinationRecords
            .AsNoTracking()
            .CountAsync(v =>
                v.Pet.IsActive &&
                v.Pet.Owner.IsActive &&
                v.NextDueDate != null &&
                v.NextDueDate < today);

        var query = _db.Pets
            .AsNoTracking()
            .Where(p => p.IsActive && p.Owner.IsActive);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = $"%{search.Trim()}%";
            query = query.Where(p =>
                EF.Functions.ILike(p.Name, term) ||
                EF.Functions.ILike(p.Breed, term) ||
                EF.Functions.ILike(p.Owner.FullName, term));
        }

        if (speciesId.HasValue)
        {
            query = query.Where(p => p.SpeciesId == speciesId.Value);
        }

        if (string.Equals(dueFilter, "overdue", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(p => p.VaccinationRecords.Any(v => v.NextDueDate != null && v.NextDueDate < today));
        }
        else if (string.Equals(dueFilter, "upcoming", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(p => p.VaccinationRecords.Any(v =>
                v.NextDueDate != null && v.NextDueDate >= today && v.NextDueDate <= soonThreshold));
        }

        var rows = await query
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
                OwnerName = p.Owner.FullName,
                OwnerPhone = p.Owner.PhoneNumber,
                VaccinationCount = p.VaccinationRecords.Count,
                Overdue = p.VaccinationRecords
                    .Where(v => v.NextDueDate != null && v.NextDueDate < today)
                    .OrderBy(v => v.NextDueDate)
                    .ThenBy(v => v.Id)
                    .Select(v => new { v.NextDueDate, v.VaccineName })
                    .FirstOrDefault(),
                Upcoming = p.VaccinationRecords
                    .Where(v => v.NextDueDate != null && v.NextDueDate >= today)
                    .OrderBy(v => v.NextDueDate)
                    .ThenBy(v => v.Id)
                    .Select(v => new { v.NextDueDate, v.VaccineName })
                    .FirstOrDefault()
            })
            .ToListAsync();

        var patients = rows
            .Select(r => new VetPatientVaccinationOverviewItem(
                r.Id,
                r.Name,
                r.SpeciesName,
                r.Breed,
                r.BirthDate,
                r.WeightKg,
                r.PhotoPath,
                r.OwnerName,
                r.OwnerPhone,
                r.VaccinationCount,
                r.Overdue?.NextDueDate,
                r.Overdue?.VaccineName,
                r.Upcoming?.NextDueDate,
                r.Upcoming?.VaccineName))
            .ToList();

        return new VetPatientsIndexViewModel
        {
            Search = search?.Trim(),
            SpeciesId = speciesId,
            DueFilter = dueFilter,
            TotalActivePatients = totalActivePatients,
            TotalVaccinationRecords = totalVaccinationRecords,
            UpcomingWithin30DaysCount = upcomingCount,
            OverdueCount = overdueCount,
            SpeciesOptions = speciesOptions,
            Patients = patients
        };
    }

    public async Task<VetPetVaccinationsViewModel?> GetPetVaccinationsAsync(int petId)
    {
        return await _db.Pets
            .AsNoTracking()
            .Where(p => p.Id == petId)
            .OrderBy(p => p.Id)
            .Select(p => new VetPetVaccinationsViewModel(
                p.Id,
                p.Name,
                p.Species.Name,
                p.Breed,
                p.BirthDate,
                p.WeightKg,
                p.PhotoPath,
                p.IsActive,
                p.Owner.FullName,
                p.Owner.PhoneNumber,
                p.VaccinationRecords
                    .OrderByDescending(v => v.AdministeredDate)
                    .ThenByDescending(v => v.Id)
                    .Select(v => new VetVaccinationRecordItem(
                        v.Id,
                        v.VaccineName,
                        v.AdministeredDate,
                        v.NextDueDate,
                        v.Notes,
                        v.RecordedByUser != null ? v.RecordedByUser.FullName : null,
                        v.CreatedAtUtc))
                    .ToList()))
            .FirstOrDefaultAsync();
    }

    public async Task<VaccinationFormViewModel?> BuildCreateFormAsync(int petId, int? returnAppointmentId = null)
    {
        var pet = await _db.Pets
            .AsNoTracking()
            .Where(p => p.Id == petId && p.IsActive)
            .OrderBy(p => p.Id)
            .Select(p => new
            {
                p.Id,
                p.Name,
                SpeciesName = p.Species.Name,
                OwnerName = p.Owner.FullName,
                p.BirthDate
            })
            .FirstOrDefaultAsync();

        if (pet is null)
            return null;

        return new VaccinationFormViewModel
        {
            PetId = pet.Id,
            PetName = pet.Name,
            PetSpecies = pet.SpeciesName,
            OwnerName = pet.OwnerName,
            PetBirthDate = pet.BirthDate,
            AdministeredDate = ClinicTimeHelper.Today,
            ReturnAppointmentId = returnAppointmentId
        };
    }

    public async Task<VaccinationFormViewModel?> GetForEditAsync(int id)
    {
        return await _db.VaccinationRecords
            .AsNoTracking()
            .Where(v => v.Id == id)
            .OrderBy(v => v.Id)
            .Select(v => new VaccinationFormViewModel
            {
                Id = v.Id,
                PetId = v.PetId,
                PetName = v.Pet.Name,
                PetSpecies = v.Pet.Species.Name,
                OwnerName = v.Pet.Owner.FullName,
                PetBirthDate = v.Pet.BirthDate,
                VaccineName = v.VaccineName,
                AdministeredDate = v.AdministeredDate,
                NextDueDate = v.NextDueDate,
                Notes = v.Notes
            })
            .FirstOrDefaultAsync();
    }

    public async Task<bool> HydratePetContextAsync(VaccinationFormViewModel model)
    {
        var pet = await _db.Pets
            .AsNoTracking()
            .Where(p => p.Id == model.PetId)
            .OrderBy(p => p.Id)
            .Select(p => new
            {
                p.Name,
                SpeciesName = p.Species.Name,
                OwnerName = p.Owner.FullName,
                p.BirthDate
            })
            .FirstOrDefaultAsync();

        if (pet is null)
            return false;

        model.PetName = pet.Name;
        model.PetSpecies = pet.SpeciesName;
        model.OwnerName = pet.OwnerName;
        model.PetBirthDate = pet.BirthDate;
        return true;
    }

    public async Task<ServiceResult<int>> CreateAsync(VaccinationFormViewModel model, string vetUserId)
    {
        var pet = await _db.Pets
            .AsNoTracking()
            .Where(p => p.Id == model.PetId && p.IsActive)
            .OrderBy(p => p.Id)
            .Select(p => new { p.Id, p.BirthDate })
            .FirstOrDefaultAsync();

        if (pet is null)
            return ServiceResult<int>.Fail("Evcil hayvan kaydı bulunamadı veya pasif durumda.");

        var validationError = ValidateVaccinationDates(model.AdministeredDate, model.NextDueDate, pet.BirthDate);
        if (validationError is not null)
            return ServiceResult<int>.Fail(validationError);

        var record = new VaccinationRecord
        {
            PetId = pet.Id,
            VaccineName = model.VaccineName.Trim(),
            AdministeredDate = model.AdministeredDate,
            NextDueDate = model.NextDueDate,
            Notes = string.IsNullOrWhiteSpace(model.Notes) ? null : model.Notes.Trim(),
            RecordedByUserId = vetUserId,
            CreatedAtUtc = DateTime.UtcNow
        };

        _db.VaccinationRecords.Add(record);
        await _db.SaveChangesAsync();

        return ServiceResult<int>.Ok(record.Id);
    }

    public async Task<ServiceResult> UpdateAsync(VaccinationFormViewModel model, string vetUserId)
    {
        var record = await _db.VaccinationRecords
            .Include(v => v.Pet)
            .Where(v => v.Id == model.Id)
            .OrderBy(v => v.Id)
            .FirstOrDefaultAsync();

        if (record is null)
            return ServiceResult.Fail("Aşı kaydı bulunamadı.");

        var validationError = ValidateVaccinationDates(model.AdministeredDate, model.NextDueDate, record.Pet.BirthDate);
        if (validationError is not null)
            return ServiceResult.Fail(validationError);

        record.VaccineName = model.VaccineName.Trim();
        record.AdministeredDate = model.AdministeredDate;
        record.NextDueDate = model.NextDueDate;
        record.Notes = string.IsNullOrWhiteSpace(model.Notes) ? null : model.Notes.Trim();
        record.RecordedByUserId ??= vetUserId;

        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult<int>> DeleteAsync(int id)
    {
        var record = await _db.VaccinationRecords
            .Where(v => v.Id == id)
            .OrderBy(v => v.Id)
            .FirstOrDefaultAsync();

        if (record is null)
            return ServiceResult<int>.Fail("Aşı kaydı bulunamadı.");

        var petId = record.PetId;
        _db.VaccinationRecords.Remove(record);
        await _db.SaveChangesAsync();

        return ServiceResult<int>.Ok(petId);
    }

    public async Task<(PetVaccinationAccessOutcome Outcome, PetVaccinationReportDto? Report)> GetPetVaccinationReportForApiAsync(
        int petId,
        string currentUserId,
        bool canViewAllPets)
    {
        var pet = await _db.Pets
            .AsNoTracking()
            .Where(p => p.Id == petId && (canViewAllPets || p.IsActive))
            .OrderBy(p => p.Id)
            .Select(p => new
            {
                p.Id,
                p.OwnerId,
                p.Name,
                SpeciesName = p.Species.Name,
                p.Breed,
                Records = p.VaccinationRecords
                    .OrderByDescending(v => v.AdministeredDate)
                    .ThenByDescending(v => v.Id)
                    .Select(v => new
                    {
                        v.Id,
                        v.VaccineName,
                        v.AdministeredDate,
                        v.NextDueDate,
                        v.Notes,
                        RecordedBy = v.RecordedByUser != null ? v.RecordedByUser.FullName : null
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync();

        if (pet is null)
            return (PetVaccinationAccessOutcome.NotFound, null);

        if (!canViewAllPets && !string.Equals(pet.OwnerId, currentUserId, StringComparison.Ordinal))
            return (PetVaccinationAccessOutcome.Forbidden, null);

        var today = ClinicTimeHelper.Today;

        string ClassifyStatus(DateOnly? nextDue)
        {
            if (!nextDue.HasValue) return "Tek Doz";
            if (nextDue.Value < today) return "Süresi Geçti";
            if (nextDue.Value <= today.AddDays(30)) return "Yaklaşıyor";
            return "Planlandı";
        }

        var allDtos = pet.Records
            .Select(v => new VaccinationRecordDto(
                v.Id,
                v.VaccineName,
                v.AdministeredDate,
                v.NextDueDate,
                ClassifyStatus(v.NextDueDate),
                v.Notes,
                v.RecordedBy))
            .ToList();

        var overdue = allDtos
            .Where(v => v.NextDueDate.HasValue && v.NextDueDate.Value < today)
            .OrderBy(v => v.NextDueDate)
            .ToList();

        var upcoming = allDtos
            .Where(v => v.NextDueDate.HasValue && v.NextDueDate.Value >= today)
            .OrderBy(v => v.NextDueDate)
            .ToList();

        var report = new PetVaccinationReportDto(
            pet.Id,
            pet.Name,
            pet.SpeciesName,
            pet.Breed,
            allDtos.Count,
            overdue,
            upcoming,
            allDtos);

        return (PetVaccinationAccessOutcome.Found, report);
    }

    private static string? ValidateVaccinationDates(DateOnly administeredDate, DateOnly? nextDueDate, DateOnly petBirthDate)
    {
        var today = ClinicTimeHelper.Today;

        if (administeredDate > today)
            return "Aşı uygulama tarihi bugünden ileri bir tarih olamaz.";

        if (administeredDate < petBirthDate)
            return $"Aşı uygulama tarihi hayvanın doğum tarihinden ({petBirthDate:dd.MM.yyyy}) önce olamaz.";

        if (nextDueDate.HasValue && nextDueDate.Value <= administeredDate)
            return "Sonraki doz tarihi, uygulama tarihinden sonra olmalıdır.";

        return null;
    }
}

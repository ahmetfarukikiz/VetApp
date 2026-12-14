using Microsoft.EntityFrameworkCore;
using VetApp.Data;
using VetApp.Entities;
using VetApp.Models.ViewModels.Admin;

namespace VetApp.Services;

public class ServiceCatalogService
{
    private readonly ApplicationDbContext _db;

    public ServiceCatalogService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<List<ClinicServiceListItemViewModel>> GetAllAsync()
    {
        return await _db.ClinicServices
            .AsNoTracking()
            .OrderByDescending(s => s.IsActive)
            .ThenBy(s => s.Name)
            .Select(s => new ClinicServiceListItemViewModel(
                s.Id,
                s.Name,
                s.Description,
                s.DurationMinutes,
                s.Price,
                s.IsActive,
                s.Appointments.Count,
                s.Veterinarians.Count(v => v.User.IsActive),
                s.TargetSpecies.OrderBy(sp => sp.Name).Select(sp => sp.Name).ToList()))
            .ToListAsync();
    }

    public async Task<ClinicServiceFormViewModel> BuildCreateFormAsync()
    {
        return new ClinicServiceFormViewModel
        {
            AllSpecies = await GetAllSpeciesOptionsAsync()
        };
    }

    public async Task PopulateSpeciesOptionsAsync(ClinicServiceFormViewModel model)
    {
        model.AllSpecies = await GetAllSpeciesOptionsAsync();
    }

    public async Task<ClinicServiceFormViewModel?> GetForEditAsync(int id)
    {
        var model = await _db.ClinicServices
            .AsNoTracking()
            .Where(s => s.Id == id)
            .OrderBy(s => s.Id)
            .Select(s => new ClinicServiceFormViewModel
            {
                Id = s.Id,
                Name = s.Name,
                Description = s.Description,
                DurationMinutes = s.DurationMinutes,
                Price = s.Price,
                SelectedSpeciesIds = s.TargetSpecies.Select(sp => sp.Id).ToList()
            })
            .FirstOrDefaultAsync();

        if (model is null)
            return null;

        model.AllSpecies = await GetAllSpeciesOptionsAsync();
        return model;
    }

    public async Task<ServiceResult> CreateAsync(ClinicServiceFormViewModel model)
    {
        var normalizedName = model.Name.Trim();
        var exists = await _db.ClinicServices
            .AnyAsync(s => EF.Functions.ILike(s.Name, normalizedName));

        if (exists)
            return ServiceResult.Fail("Bu isimde bir hizmet zaten kayıtlı.");

        var selectedIds = model.SelectedSpeciesIds.Distinct().ToList();
        var targetSpecies = selectedIds.Count > 0
            ? await _db.Species.Where(sp => selectedIds.Contains(sp.Id)).ToListAsync()
            : [];

        var item = new ClinicServiceItem
        {
            Name = normalizedName,
            Description = model.Description?.Trim(),
            DurationMinutes = model.DurationMinutes,
            Price = model.Price,
            IsActive = true,
            TargetSpecies = targetSpecies
        };

        _db.ClinicServices.Add(item);
        await _db.SaveChangesAsync();

        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> UpdateAsync(ClinicServiceFormViewModel model)
    {
        var item = await _db.ClinicServices
            .Include(s => s.TargetSpecies)
            .Where(s => s.Id == model.Id)
            .OrderBy(s => s.Id)
            .FirstOrDefaultAsync();

        if (item is null)
            return ServiceResult.Fail("Hizmet bulunamadı.");

        var normalizedName = model.Name.Trim();
        var duplicateExists = await _db.ClinicServices
            .AnyAsync(s => s.Id != model.Id && EF.Functions.ILike(s.Name, normalizedName));

        if (duplicateExists)
            return ServiceResult.Fail("Bu isimde başka bir hizmet zaten kayıtlı.");

        item.Name = normalizedName;
        item.Description = model.Description?.Trim();
        item.DurationMinutes = model.DurationMinutes;
        item.Price = model.Price;

        item.TargetSpecies.Clear();
        var selectedIds = model.SelectedSpeciesIds.Distinct().ToList();
        if (selectedIds.Count > 0)
        {
            var matchedSpecies = await _db.Species
                .Where(sp => selectedIds.Contains(sp.Id))
                .ToListAsync();

            foreach (var sp in matchedSpecies)
            {
                item.TargetSpecies.Add(sp);
            }
        }

        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult<string>> DeleteAsync(int id)
    {
        var item = await _db.ClinicServices.FindAsync(id);
        if (item is null)
            return ServiceResult<string>.Fail("Hizmet bulunamadı.");

        var hasAppointments = await _db.Appointments.AnyAsync(a => a.ServiceId == id);
        if (hasAppointments)
        {
            // Randevu geçmişi ve ciro bütünlüğü için fiziksel silme yerine Soft Delete uygulanır.
            item.IsActive = false;
            await _db.SaveChangesAsync();
            return ServiceResult<string>.Ok(
                $"'{item.Name}' hizmetine bağlı randevu kayıtları bulunduğu için pasife alındı.");
        }

        _db.ClinicServices.Remove(item);
        await _db.SaveChangesAsync();
        return ServiceResult<string>.Ok($"'{item.Name}' hizmeti kalıcı olarak silindi.");
    }

    public async Task<ServiceResult<string>> RestoreAsync(int id)
    {
        var item = await _db.ClinicServices.FindAsync(id);
        if (item is null)
            return ServiceResult<string>.Fail("Hizmet bulunamadı.");

        item.IsActive = true;
        await _db.SaveChangesAsync();
        return ServiceResult<string>.Ok($"'{item.Name}' hizmeti yeniden aktifleştirildi.");
    }

    private async Task<List<SpeciesCheckItem>> GetAllSpeciesOptionsAsync()
    {
        return await _db.Species
            .AsNoTracking()
            .OrderBy(s => s.Id)
            .Select(s => new SpeciesCheckItem(s.Id, s.Name))
            .ToListAsync();
    }
}

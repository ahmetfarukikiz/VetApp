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
                s.Veterinarians.Count(v => v.User.IsActive)))
            .ToListAsync();
    }

    public async Task<ClinicServiceFormViewModel?> GetForEditAsync(int id)
    {
        return await _db.ClinicServices
            .AsNoTracking()
            .Where(s => s.Id == id)
            .Select(s => new ClinicServiceFormViewModel
            {
                Id = s.Id,
                Name = s.Name,
                Description = s.Description,
                DurationMinutes = s.DurationMinutes,
                Price = s.Price
            })
            .FirstOrDefaultAsync();
    }

    public async Task<ServiceResult> CreateAsync(ClinicServiceFormViewModel model)
    {
        var normalizedName = model.Name.Trim();
        var exists = await _db.ClinicServices
            .AnyAsync(s => EF.Functions.ILike(s.Name, normalizedName)); // == opr. büyük küçük duyarlı

        if (exists)
            return ServiceResult.Fail("Bu isimde bir hizmet zaten kayıtlı.");

        var item = new ClinicServiceItem
        {
            Name = normalizedName,
            Description = model.Description?.Trim(),
            DurationMinutes = model.DurationMinutes,
            Price = model.Price,
            IsActive = true
        };

        _db.ClinicServices.Add(item);
        await _db.SaveChangesAsync();

        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> UpdateAsync(ClinicServiceFormViewModel model)
    {
        var item = await _db.ClinicServices.FindAsync(model.Id);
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
}

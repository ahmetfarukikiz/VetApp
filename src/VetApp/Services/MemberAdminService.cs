using Microsoft.EntityFrameworkCore;
using VetApp.Data;
using VetApp.Enums;
using VetApp.Models.ViewModels.Admin;

namespace VetApp.Services;

public class MemberAdminService
{
    private readonly ApplicationDbContext _db;
    private readonly UserDeactivationService _deactivationService;

    public MemberAdminService(
        ApplicationDbContext db,
        UserDeactivationService deactivationService)
    {
        _db = db;
        _deactivationService = deactivationService;
    }

    public async Task<List<MemberListItemViewModel>> GetAllMembersAsync(string? search = null)
    {
        var memberRoleId = await _db.Roles
            .AsNoTracking()
            .Where(r => r.Name == Roles.Member)
            .OrderBy(r => r.Id)
            .Select(r => r.Id)
            .FirstOrDefaultAsync();

        if (memberRoleId is null)
            return [];

        var query = _db.UserRoles
            .AsNoTracking()
            .Where(ur => ur.RoleId == memberRoleId)
            .Join(_db.Users, ur => ur.UserId, u => u.Id, (ur, u) => u);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = $"%{search.Trim()}%";
            query = query.Where(u =>
                EF.Functions.ILike(u.FullName, term) ||
                (u.Email != null && EF.Functions.ILike(u.Email, term)));
        }

        return await query
            .OrderByDescending(u => u.IsActive)
            .ThenByDescending(u => u.CreatedAtUtc)
            .Select(u => new MemberListItemViewModel(
                u.Id,
                u.FullName,
                u.Email ?? string.Empty,
                u.PhoneNumber,
                u.IsActive,
                u.CreatedAtUtc,
                u.Pets.Count(p => p.IsActive),
                u.Appointments.Count))
            .ToListAsync();
    }

    public async Task<ServiceResult> DeleteMemberAsync(string userId)
    {
        var isMember = await _db.Roles
            .Where(r => r.Name == Roles.Member)
            .Join(_db.UserRoles.Where(ur => ur.UserId == userId), r => r.Id, ur => ur.RoleId, (r, ur) => ur.UserId)
            .AnyAsync();

        if (!isMember)
            return ServiceResult.Fail("Üye hesabı bulunamadı.");

        return await _deactivationService.DeactivateUserAsync(
            userId,
            "Üye hesabı yönetici tarafından silindiği için randevu otomatik iptal edildi.");
    }
}

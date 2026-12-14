using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetApp.Data;
using VetApp.Entities;
using VetApp.Enums;
using VetApp.Helpers;

namespace VetApp.Services;

public class UserDeactivationService
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public UserDeactivationService(
        ApplicationDbContext db,
        UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public async Task<ServiceResult> DeactivateUserAsync(string userId, string cancelReason)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
            return ServiceResult.Fail("Kullanıcı bulunamadı.");

        if (!user.IsActive)
            return ServiceResult.Fail("Bu hesap zaten pasif durumda.");

        if (await _userManager.IsInRoleAsync(user, Roles.Admin))
            return ServiceResult.Fail("Admin hesabı silinemez.");

        await using var transaction = await _db.Database.BeginTransactionAsync();

        try
        {
            // 1. Tek doğruluk kaynağı üzerinden pasife al ve Identity kilitlemesi uygula.
            user.IsActive = false;
            user.LockoutEnabled = true;
            user.LockoutEnd = DateTimeOffset.MaxValue;

            // 2. Aynı e-posta ile ileride yeni kayıt açılabilmesi için e-posta/kullanıcı adını anonimleştir.
            var shortId = Guid.NewGuid().ToString("N")[..8];
            var anonymizedEmail = $"deleted_{shortId}_{user.Email}";
            user.Email = anonymizedEmail;
            user.NormalizedEmail = _userManager.NormalizeEmail(anonymizedEmail);
            user.UserName = anonymizedEmail;
            user.NormalizedUserName = _userManager.NormalizeName(anonymizedEmail);

            var updateResult = await _userManager.UpdateAsync(user);
            if (!updateResult.Succeeded)
            {
                await transaction.RollbackAsync();
                var error = string.Join(" ", updateResult.Errors.Select(e => e.Description));
                return ServiceResult.Fail($"Hesap güncellenemedi: {error}");
            }

            // 3. SecurityStamp yenilenerek kullanıcının aktif tarayıcı oturumu anında düşürülür.
            await _userManager.UpdateSecurityStampAsync(user);

            // 4. Henüz başlamamış aktif randevular (ve onaylanmamış Pending kayıtlar) iptal edilir;
            // saati geçmiş Approved randevular hekimin Completed/NoShow kararı için korunur.
            var today = ClinicTimeHelper.Today;
            var currentTime = ClinicTimeHelper.CurrentTime;
            var nowUtc = DateTime.UtcNow;
            var activeAppointments = await _db.Appointments
                .Where(a =>
                    (a.OwnerId == userId || a.VeterinarianProfile.UserId == userId) &&
                    (a.Status == AppointmentStatus.Pending ||
                     (a.Status == AppointmentStatus.Approved &&
                      (a.AppointmentDate > today || (a.AppointmentDate == today && a.StartTime > currentTime)))))
                .ToListAsync();

            foreach (var appointment in activeAppointments)
            {
                appointment.Status = AppointmentStatus.Cancelled;
                appointment.StatusReason = cancelReason;
                appointment.UpdatedAtUtc = nowUtc;
            }

            // 5. Kullanıcının tüm aktif MCP/API kişisel erişim anahtarları iptal edilir.
            var activeTokens = await _db.PersonalAccessTokens
                .Where(t => t.UserId == userId && !t.IsRevoked)
                .ToListAsync();

            foreach (var token in activeTokens)
            {
                token.IsRevoked = true;
            }

            await _db.SaveChangesAsync();
            await transaction.CommitAsync();

            return ServiceResult.Ok();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }
}

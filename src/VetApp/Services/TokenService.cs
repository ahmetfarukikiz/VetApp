using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetApp.Data;
using VetApp.Entities;
using VetApp.Models.ViewModels.Tokens;

namespace VetApp.Services;

public record CreatedPersonalAccessToken(
    int Id,
    string Name,
    string RawToken,
    string TokenPrefix,
    DateTime CreatedAtUtc);

public record ValidatedPatUser(
    string UserId,
    string Email,
    string FullName,
    IReadOnlyList<string> Roles);

public class TokenService
{
    private const string TokenMarkerPrefix = "vetapp_";
    private const int MaxActiveTokensPerUser = 10;

    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public TokenService(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public async Task<List<PersonalAccessTokenItemViewModel>> GetUserTokensAsync(string userId)
    {
        return await _db.PersonalAccessTokens
            .AsNoTracking()
            .Where(t => t.UserId == userId)
            .OrderBy(t => t.IsRevoked)
            .ThenByDescending(t => t.CreatedAtUtc)
            .ThenByDescending(t => t.Id)
            .Select(t => new PersonalAccessTokenItemViewModel(
                t.Id,
                t.Name,
                t.TokenPrefix,
                t.CreatedAtUtc,
                t.LastUsedAtUtc,
                t.IsRevoked))
            .ToListAsync();
    }

    public async Task<ServiceResult<CreatedPersonalAccessToken>> CreateTokenAsync(string userId, string name)
    {
        var trimmedName = name?.Trim() ?? string.Empty;
        if (trimmedName.Length < 2 || trimmedName.Length > 100)
            return ServiceResult<CreatedPersonalAccessToken>.Fail("Anahtar adı 2 ile 100 karakter arasında olmalıdır.");

        var userActive = await _db.Users
            .AsNoTracking()
            .AnyAsync(u => u.Id == userId && u.IsActive);

        if (!userActive)
            return ServiceResult<CreatedPersonalAccessToken>.Fail("Aktif kullanıcı hesabı bulunamadı.");

        var activeCount = await _db.PersonalAccessTokens
            .AsNoTracking()
            .CountAsync(t => t.UserId == userId && !t.IsRevoked);

        if (activeCount >= MaxActiveTokensPerUser)
            return ServiceResult<CreatedPersonalAccessToken>.Fail(
                $"En fazla {MaxActiveTokensPerUser} aktif erişim anahtarı bulundurabilirsiniz. Yeni anahtar üretmek için kullanmadıklarınızı iptal edin.");

        var rawToken = GenerateRawToken();
        var tokenHash = ComputeSha256Hex(rawToken);
        var tokenPrefix = rawToken[..15];
        var nowUtc = DateTime.UtcNow;

        var entity = new PersonalAccessToken
        {
            UserId = userId,
            Name = trimmedName,
            TokenHash = tokenHash,
            TokenPrefix = tokenPrefix,
            CreatedAtUtc = nowUtc,
            IsRevoked = false
        };

        _db.PersonalAccessTokens.Add(entity);
        await _db.SaveChangesAsync();

        return ServiceResult<CreatedPersonalAccessToken>.Ok(new CreatedPersonalAccessToken(
            entity.Id,
            entity.Name,
            rawToken,
            entity.TokenPrefix,
            entity.CreatedAtUtc));
    }

    public async Task<ServiceResult> RevokeTokenAsync(string userId, int tokenId)
    {
        var token = await _db.PersonalAccessTokens
            .Where(t => t.Id == tokenId && t.UserId == userId)
            .OrderBy(t => t.Id)
            .FirstOrDefaultAsync();

        if (token is null)
            return ServiceResult.Fail("Erişim anahtarı bulunamadı.");

        if (token.IsRevoked)
            return ServiceResult.Fail("Bu erişim anahtarı zaten iptal edilmiş.");

        token.IsRevoked = true;
        await _db.SaveChangesAsync();

        return ServiceResult.Ok();
    }

    public async Task<ValidatedPatUser?> ValidateTokenAsync(string rawToken)
    {
        var trimmed = rawToken?.Trim();
        if (string.IsNullOrEmpty(trimmed) || !trimmed.StartsWith(TokenMarkerPrefix, StringComparison.Ordinal))
            return null;

        var hash = ComputeSha256Hex(trimmed);
        var nowOffset = DateTimeOffset.UtcNow;

        var record = await _db.PersonalAccessTokens
            .AsNoTracking()
            .Where(t =>
                t.TokenHash == hash &&
                !t.IsRevoked &&
                t.User.IsActive &&
                (t.User.LockoutEnd == null || t.User.LockoutEnd <= nowOffset))
            .OrderBy(t => t.Id)
            .Select(t => new
            {
                t.Id,
                t.UserId,
                t.User.Email,
                t.User.FullName
            })
            .FirstOrDefaultAsync();

        if (record is null)
            return null;

        var user = await _userManager.FindByIdAsync(record.UserId);
        if (user is null || !user.IsActive)
            return null;

        var roles = await _userManager.GetRolesAsync(user);

        var nowUtc = DateTime.UtcNow;
        await _db.PersonalAccessTokens
            .Where(t => t.Id == record.Id)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.LastUsedAtUtc, nowUtc));

        return new ValidatedPatUser(
            record.UserId,
            record.Email ?? string.Empty,
            record.FullName,
            roles.ToList());
    }

    private static string GenerateRawToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(32);
        var encoded = Convert.ToBase64String(bytes)
            .Replace('+', '-')
            .Replace('/', '_')
            .TrimEnd('=');

        return TokenMarkerPrefix + encoded;
    }

    public static string ComputeSha256Hex(string input)
    {
        var hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexStringLower(hashBytes);
    }
}

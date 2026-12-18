using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using VetApp.Services;

namespace VetApp.Authentication;

public class PatAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    private const string BearerPrefix = "Bearer ";
    private readonly TokenService _tokenService;

    public PatAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        TokenService tokenService)
        : base(options, logger, encoder)
    {
        _tokenService = tokenService;
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var authHeader = Request.Headers.Authorization.ToString();
        if (string.IsNullOrWhiteSpace(authHeader) ||
            !authHeader.StartsWith(BearerPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return AuthenticateResult.NoResult();
        }

        var rawToken = authHeader[BearerPrefix.Length..].Trim();
        if (string.IsNullOrEmpty(rawToken))
            return AuthenticateResult.Fail("Bearer erişim anahtarı boş olamaz.");

        var validatedUser = await _tokenService.ValidateTokenAsync(rawToken);
        if (validatedUser is null)
            return AuthenticateResult.Fail("Geçersiz veya iptal edilmiş erişim anahtarı.");

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, validatedUser.UserId),
            new(ClaimTypes.Name, validatedUser.Email),
            new(ClaimTypes.Email, validatedUser.Email),
            new("FullName", validatedUser.FullName)
        };

        foreach (var role in validatedUser.Roles)
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        var identity = new ClaimsIdentity(claims, Scheme.Name);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, Scheme.Name);

        return AuthenticateResult.Success(ticket);
    }

    protected override async Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status401Unauthorized;
        Response.Headers.WWWAuthenticate = "Bearer realm=\"VetApp MCP\"";
        Response.ContentType = "application/json; charset=utf-8";
        await Response.WriteAsJsonAsync(new
        {
            error = "Bu MCP sunucusuna erişmek için geçerli bir Bearer erişim anahtarı (Authorization: Bearer <anahtar>) gereklidir."
        });
    }

    protected override async Task HandleForbiddenAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        Response.ContentType = "application/json; charset=utf-8";
        await Response.WriteAsJsonAsync(new
        {
            error = "Bu MCP sunucusuna yalnızca Hayvan Sahibi hesapları erişebilir."
        });
    }
}

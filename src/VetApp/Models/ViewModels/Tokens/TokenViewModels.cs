using System.ComponentModel.DataAnnotations;

namespace VetApp.Models.ViewModels.Tokens;

public record PersonalAccessTokenItemViewModel(
    int Id,
    string Name,
    string TokenPrefix,
    DateTime CreatedAtUtc,
    DateTime? LastUsedAtUtc,
    bool IsRevoked);

public class CreateTokenFormModel
{
    [Required(ErrorMessage = "Anahtar adı zorunludur.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Anahtar adı 2 ile 100 karakter arasında olmalıdır.")]
    [Display(Name = "Anahtar Adı")]
    public string Name { get; set; } = string.Empty;
}

public class TokensIndexViewModel
{
    public List<PersonalAccessTokenItemViewModel> Tokens { get; set; } = [];
    public CreateTokenFormModel NewTokenForm { get; set; } = new();
    public string? NewlyCreatedRawToken { get; set; }
    public string? NewlyCreatedTokenName { get; set; }
    public string McpEndpointUrl { get; set; } = string.Empty;
    public int ActiveTokenCount => Tokens.Count(t => !t.IsRevoked);
}

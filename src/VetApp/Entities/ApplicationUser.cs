using Microsoft.AspNetCore.Identity;

namespace VetApp.Entities;

//Id, Email, UserName, PasswordHash, PhoneNumber, LockoutEnd alanları identityUser'dan hazır olarak gelir.
public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;
    public string? ProfilePhotoPath { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public VeterinarianProfile? VeterinarianProfile { get; set; }

    //Pets ve Appointments bölümü sadece üyeler içindir.
    //Veterinerler VeterinarianProfile tablosundan kendisine alınan randevuları takip eder.
    public ICollection<Pet> Pets { get; set; } = new List<Pet>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
    public ICollection<PersonalAccessToken> PersonalAccessTokens { get; set; } = new List<PersonalAccessToken>();
}

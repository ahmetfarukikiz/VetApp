using Microsoft.AspNetCore.Identity;

namespace VetApp.Helpers;

public static class IdentityErrorTranslator
{
    public static string Translate(IdentityError error) => error.Code switch
    {
        "PasswordMismatch" => "Mevcut şifreniz hatalı.",
        "PasswordTooShort" => "Şifreniz en az 6 karakter olmalıdır.",
        "PasswordRequiresDigit" => "Şifreniz en az bir rakam (0-9) içermelidir.",
        "PasswordRequiresLower" => "Şifreniz en az bir küçük harf (a-z) içermelidir.",
        "PasswordRequiresUpper" => "Şifreniz en az bir büyük harf (A-Z) içermelidir.",
        "DuplicateEmail" or "DuplicateUserName" => "Bu e-posta adresi zaten kullanılmaktadır.",
        _ => error.Description
    };
}

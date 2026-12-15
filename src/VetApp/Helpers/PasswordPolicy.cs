namespace VetApp.Helpers;

public static class PasswordPolicy
{
    // ASP.NET Core Identity PasswordValidator ASCII a-z, A-Z ve 0-9 denetler; istemci ve sunucu birebir eşleşir.
    public const string Pattern = @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d).{6,100}$";

    public const string ErrorMessage =
        "Şifreniz en az 6 karakter olmalı; en az 1 büyük harf (A-Z), 1 küçük harf (a-z) ve 1 rakam (0-9) içermelidir.";

    public const string SummaryText =
        "En az 6 karakter, en az 1 büyük harf (A-Z), 1 küçük harf (a-z) ve 1 rakam (0-9) içermelidir.";
}

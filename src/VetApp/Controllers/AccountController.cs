using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetApp.Entities;
using VetApp.Enums;
using VetApp.Models.ViewModels.Account;

namespace VetApp.Controllers;

public class AccountController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;

    public AccountController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager)
    {
        _userManager = userManager;
        _signInManager = signInManager;
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction(nameof(HomeController.Index), "Home");

        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var email = model.Email.Trim();
        var user = await _userManager.FindByEmailAsync(email);

        if (user is null || !user.IsActive)
        {
            ModelState.AddModelError(string.Empty, "E-posta adresi veya şifre hatalı.");
            return View(model);
        }

        var result = await _signInManager.PasswordSignInAsync(
            user,
            model.Password,
            isPersistent: model.RememberMe,
            lockoutOnFailure: true);

        if (result.Succeeded)
        {
            TempData["SuccessMessage"] = $"Hoş geldiniz, {user.FullName}!";

            if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
                return LocalRedirect(model.ReturnUrl);

            return await RedirectByRoleAsync(user);
        }

        if (result.IsLockedOut)
        {
            ModelState.AddModelError(string.Empty, "Hesabınız geçici olarak kilitlenmiştir. Lütfen daha sonra tekrar deneyin.");
            return View(model);
        }

        ModelState.AddModelError(string.Empty, "E-posta adresi veya şifre hatalı.");
        return View(model);
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Register(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction(nameof(HomeController.Index), "Home");

        return View(new RegisterViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var email = model.Email.Trim();
        var existingUser = await _userManager.FindByEmailAsync(email);
        if (existingUser is not null)
        {
            ModelState.AddModelError(nameof(model.Email), "Bu e-posta adresi ile kayıtlı bir hesap zaten mevcut.");
            return View(model);
        }

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = model.FullName.Trim(),
            PhoneNumber = model.PhoneNumber.Trim(),
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        var createResult = await _userManager.CreateAsync(user, model.Password);
        if (!createResult.Succeeded)
        {
            foreach (var error in createResult.Errors)
            {
                ModelState.AddModelError(string.Empty, TranslateIdentityError(error));
            }
            return View(model);
        }

        // Kayıt olan herkes yalnızca Hayvan Sahibi (Member) rolünü alır.
        await _userManager.AddToRoleAsync(user, Roles.Member);
        await _signInManager.SignInAsync(user, isPersistent: false);

        TempData["SuccessMessage"] = $"Aramıza hoş geldiniz, {user.FullName}! Hesabınız başarıyla oluşturuldu.";

        if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            return LocalRedirect(model.ReturnUrl);

        return RedirectToAction(nameof(HomeController.Index), "Home");
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        TempData["InfoMessage"] = "Oturumunuz güvenli şekilde sonlandırıldı.";
        return RedirectToAction(nameof(HomeController.Index), "Home");
    }

    [HttpGet]
    public IActionResult AccessDenied()
    {
        return View();
    }

    private async Task<IActionResult> RedirectByRoleAsync(ApplicationUser user)
    {
        // Modül 5 (Admin Paneli) ve Modül 10 (Veteriner Paneli) eklendikçe
        // bu yönlendirmeler ilgili panellere doğrudan bağlanacaktır.
        if (await _userManager.IsInRoleAsync(user, Roles.Admin))
            return RedirectToAction(nameof(HomeController.Index), "Home");

        if (await _userManager.IsInRoleAsync(user, Roles.Veterinarian))
            return RedirectToAction(nameof(HomeController.Index), "Home");

        return RedirectToAction(nameof(HomeController.Index), "Home");
    }

    private static string TranslateIdentityError(IdentityError error) => error.Code switch
    {
        "PasswordTooShort" => "Şifreniz en az 6 karakter olmalıdır.",
        "PasswordRequiresDigit" => "Şifreniz en az bir rakam (0-9) içermelidir.",
        "PasswordRequiresLower" => "Şifreniz en az bir küçük harf (a-z) içermelidir.",
        "DuplicateEmail" or "DuplicateUserName" => "Bu e-posta adresi zaten kullanılmaktadır.",
        _ => error.Description
    };
}

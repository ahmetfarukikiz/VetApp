using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetApp.Entities;
using VetApp.Enums;
using VetApp.Helpers;
using VetApp.Models.ViewModels.Vet;
using VetApp.Services;

namespace VetApp.Areas.Vet.Controllers;

[Area("Vet")]
[Authorize(Roles = Roles.Veterinarian)]
public class ProfileController : Controller
{
    private readonly VetProfileService _vetProfileService;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;

    public ProfileController(
        VetProfileService vetProfileService,
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager)
    {
        _vetProfileService = vetProfileService;
        _userManager = userManager;
        _signInManager = signInManager;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var pageModel = await _vetProfileService.BuildProfilePageAsync(GetCurrentUserId());
        if (pageModel is null)
            return NotFound();

        return View(pageModel);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateProfile([Bind(Prefix = "Profile")] VetProfileUpdateViewModel model)
    {
        var userId = GetCurrentUserId();

        if (!ModelState.IsValid)
        {
            var invalidPage = await _vetProfileService.BuildProfilePageAsync(userId, profileOverride: model);
            if (invalidPage is null)
                return NotFound();

            return View(nameof(Index), invalidPage);
        }

        var result = await _vetProfileService.UpdateProfileAsync(userId, model);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
            var failedPage = await _vetProfileService.BuildProfilePageAsync(userId, profileOverride: model);
            if (failedPage is null)
                return NotFound();

            return View(nameof(Index), failedPage);
        }

        TempData["SuccessMessage"] = "Profil bilgileriniz ve müsaitlik saatleriniz güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword([Bind(Prefix = "ChangePassword")] VetChangePasswordViewModel model)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null)
            return Challenge();

        if (!ModelState.IsValid)
        {
            var invalidPage = await _vetProfileService.BuildProfilePageAsync(user.Id, passwordOverride: model);
            if (invalidPage is null)
                return NotFound();

            return View(nameof(Index), invalidPage);
        }

        var changeResult = await _userManager.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
        if (!changeResult.Succeeded)
        {
            foreach (var error in changeResult.Errors)
            {
                var key = error.Code == "PasswordMismatch"
                    ? "ChangePassword.CurrentPassword"
                    : "ChangePassword.NewPassword";
                ModelState.AddModelError(key, IdentityErrorTranslator.Translate(error));
            }

            var failedPage = await _vetProfileService.BuildProfilePageAsync(user.Id, passwordOverride: model);
            if (failedPage is null)
                return NotFound();

            return View(nameof(Index), failedPage);
        }

        await _signInManager.RefreshSignInAsync(user);

        TempData["SuccessMessage"] = "Şifreniz başarıyla değiştirildi.";
        return RedirectToAction(nameof(Index));
    }

    private string GetCurrentUserId() =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("Oturum açmış veteriner kimliği okunamadı.");
}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetApp.Entities;
using VetApp.Enums;
using VetApp.Helpers;
using VetApp.Models.ViewModels.Profile;
using VetApp.Services;

namespace VetApp.Controllers;

[Authorize(Roles = Roles.Member)]
public class ProfileController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly UserDeactivationService _deactivationService;
    private readonly PetService _petService;

    public ProfileController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        UserDeactivationService deactivationService,
        PetService petService)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _deactivationService = deactivationService;
        _petService = petService;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null)
            return Challenge();

        var pageModel = await BuildPageModelAsync(user);
        return View(pageModel);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateProfile([Bind(Prefix = "Profile")] UpdateMemberProfileViewModel model)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null)
            return Challenge();

        if (!ModelState.IsValid)
        {
            var invalidPage = await BuildPageModelAsync(user, profileOverride: model);
            return View(nameof(Index), invalidPage);
        }

        var newEmail = model.Email.Trim();
        var emailChanged = !string.Equals(user.Email, newEmail, StringComparison.OrdinalIgnoreCase);

        if (emailChanged)
        {
            var existingUser = await _userManager.FindByEmailAsync(newEmail);
            if (existingUser is not null && existingUser.Id != user.Id)
            {
                ModelState.AddModelError("Profile.Email", "Bu e-posta adresi başka bir hesap tarafından kullanılıyor.");
                var duplicatePage = await BuildPageModelAsync(user, profileOverride: model);
                return View(nameof(Index), duplicatePage);
            }

            user.Email = newEmail;
            user.UserName = newEmail;
        }

        user.FullName = model.FullName.Trim();
        user.PhoneNumber = model.PhoneNumber.Trim();

        var updateResult = await _userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
        {
            foreach (var error in updateResult.Errors)
            {
                ModelState.AddModelError("Profile.Email", IdentityErrorTranslator.Translate(error));
            }
            var failedPage = await BuildPageModelAsync(user, profileOverride: model);
            return View(nameof(Index), failedPage);
        }

        // Üst menü ve sol paneldeki FullName / Email claim'lerinin anında güncellenmesi için oturumu yenile.
        await _signInManager.RefreshSignInAsync(user);

        TempData["SuccessMessage"] = "Profil bilgileriniz başarıyla güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword([Bind(Prefix = "ChangePassword")] ChangePasswordViewModel model)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null)
            return Challenge();

        if (!ModelState.IsValid)
        {
            var invalidPage = await BuildPageModelAsync(user, passwordOverride: model);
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

            var failedPage = await BuildPageModelAsync(user, passwordOverride: model);
            return View(nameof(Index), failedPage);
        }

        await _signInManager.RefreshSignInAsync(user);

        TempData["SuccessMessage"] = "Şifreniz başarıyla değiştirildi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAccount([Bind(Prefix = "DeleteAccount")] DeleteAccountViewModel model)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null)
            return Challenge();

        if (!ModelState.IsValid)
        {
            var invalidPage = await BuildPageModelAsync(user, deleteOverride: model);
            return View(nameof(Index), invalidPage);
        }

        var passwordValid = await _userManager.CheckPasswordAsync(user, model.ConfirmPassword);
        if (!passwordValid)
        {
            ModelState.AddModelError("DeleteAccount.ConfirmPassword", "Girdiğiniz şifre hatalı. Hesap silme işlemi iptal edildi.");
            var wrongPasswordPage = await BuildPageModelAsync(user, deleteOverride: model);
            return View(nameof(Index), wrongPasswordPage);
        }

        var result = await _deactivationService.DeactivateUserAsync(
            user.Id,
            "Üye kendi hesabını sildiği için randevu otomatik iptal edildi.");

        if (!result.Succeeded)
        {
            TempData["ErrorMessage"] = result.ErrorMessage;
            return RedirectToAction(nameof(Index));
        }

        await _signInManager.SignOutAsync();
        TempData["InfoMessage"] = "Hesabınız başarıyla silindi. Aktif randevularınız iptal edildi ve oturumunuz sonlandırıldı.";
        return RedirectToAction(nameof(HomeController.Index), "Home");
    }

    private async Task<MemberProfilePageViewModel> BuildPageModelAsync(
        ApplicationUser user,
        UpdateMemberProfileViewModel? profileOverride = null,
        ChangePasswordViewModel? passwordOverride = null,
        DeleteAccountViewModel? deleteOverride = null)
    {
        var summary = await _petService.GetMemberSummaryAsync(user.Id);

        return new MemberProfilePageViewModel
        {
            Profile = profileOverride ?? new UpdateMemberProfileViewModel
            {
                FullName = user.FullName,
                Email = user.Email ?? string.Empty,
                PhoneNumber = user.PhoneNumber ?? string.Empty
            },
            ChangePassword = passwordOverride ?? new ChangePasswordViewModel(),
            DeleteAccount = deleteOverride ?? new DeleteAccountViewModel(),
            CreatedAtUtc = user.CreatedAtUtc,
            ActivePetCount = summary.ActivePetCount,
            ActiveAppointmentCount = summary.ActiveAppointmentCount
        };
    }
}

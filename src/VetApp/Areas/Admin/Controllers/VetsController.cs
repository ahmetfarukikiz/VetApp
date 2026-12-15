using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetApp.Enums;
using VetApp.Helpers;
using VetApp.Models.ViewModels.Admin;
using VetApp.Services;

namespace VetApp.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = Roles.Admin)]
public class VetsController : Controller
{
    private readonly VeterinarianAdminService _vetService;

    public VetsController(VeterinarianAdminService vetService)
    {
        _vetService = vetService;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var vets = await _vetService.GetAllAsync();
        return View(vets);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var model = await _vetService.BuildCreateViewModelAsync();
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VeterinarianCreateViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await _vetService.PopulateFormOptionsAsync(model);
            return View(model);
        }

        var result = await _vetService.CreateAsync(model);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
            await _vetService.PopulateFormOptionsAsync(model);
            return View(model);
        }

        TempData["SuccessMessage"] = $"'{model.FullName.Trim()}' veteriner hesabı başarıyla oluşturuldu.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var model = await _vetService.GetForEditAsync(id);
        if (model is null)
            return NotFound();

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(VeterinarianEditViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await _vetService.PopulateFormOptionsAsync(model);
            return View(model);
        }

        var result = await _vetService.UpdateAsync(model);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
            await _vetService.PopulateFormOptionsAsync(model);
            return View(model);
        }

        TempData["SuccessMessage"] = $"'{model.FullName.Trim()}' bilgileri güncellendi.";
        return RedirectToAction(nameof(Edit), new { id = model.ProfileId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(VeterinarianResetPasswordViewModel model)
    {
        if (!ModelState.IsValid)
        {
            var firstError = ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .FirstOrDefault(m => !string.IsNullOrWhiteSpace(m));

            TempData["ErrorMessage"] = firstError ?? PasswordPolicy.ErrorMessage;
            return RedirectToAction(nameof(Edit), new { id = model.ProfileId });
        }

        var result = await _vetService.ResetPasswordAsync(model);
        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Succeeded
            ? "Veteriner şifresi güncellendi ve mevcut oturumu güvenlik amacıyla sonlandırıldı."
            : result.ErrorMessage;

        return RedirectToAction(nameof(Edit), new { id = model.ProfileId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _vetService.DeleteAsync(id);
        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Succeeded
            ? "Veteriner hesabı pasife alındı, aktif randevuları iptal edildi ve e-posta adresi anonimleştirildi."
            : result.ErrorMessage;

        return RedirectToAction(nameof(Index));
    }
}

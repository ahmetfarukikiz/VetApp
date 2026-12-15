using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetApp.Enums;
using VetApp.Models.ViewModels.Vet;
using VetApp.Services;

namespace VetApp.Areas.Vet.Controllers;

[Area("Vet")]
[Authorize(Roles = Roles.Veterinarian)]
public class VaccinationsController : Controller
{
    private readonly VaccinationService _vaccinationService;

    public VaccinationsController(VaccinationService vaccinationService)
    {
        _vaccinationService = vaccinationService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? search = null, int? speciesId = null, string? dueFilter = null)
    {
        var model = await _vaccinationService.GetPatientsIndexAsync(search, speciesId, dueFilter);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Pet(int id)
    {
        var model = await _vaccinationService.GetPetVaccinationsAsync(id);
        if (model is null)
            return NotFound();

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Create(int petId, int? returnAppointmentId = null)
    {
        var model = await _vaccinationService.BuildCreateFormAsync(petId, returnAppointmentId);
        if (model is null)
            return NotFound();

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VaccinationFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            if (!await _vaccinationService.HydratePetContextAsync(model))
                return NotFound();

            return View(model);
        }

        var result = await _vaccinationService.CreateAsync(model, GetCurrentUserId());
        if (!result.Succeeded)
        {
            if (!await _vaccinationService.HydratePetContextAsync(model))
                return NotFound();

            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
            return View(model);
        }

        TempData["SuccessMessage"] = $"'{model.VaccineName.Trim()}' aşı kaydı başarıyla eklendi.";

        if (model.ReturnAppointmentId.HasValue)
        {
            return RedirectToAction("Details", "Appointments", new { area = "Vet", id = model.ReturnAppointmentId.Value });
        }

        return RedirectToAction(nameof(Pet), new { id = model.PetId });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var model = await _vaccinationService.GetForEditAsync(id);
        if (model is null)
            return NotFound();

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VaccinationFormViewModel model)
    {
        if (id != model.Id)
            return NotFound();

        if (!ModelState.IsValid)
        {
            if (!await _vaccinationService.HydratePetContextAsync(model))
                return NotFound();

            return View(model);
        }

        var result = await _vaccinationService.UpdateAsync(model, GetCurrentUserId());
        if (!result.Succeeded)
        {
            if (!await _vaccinationService.HydratePetContextAsync(model))
                return NotFound();

            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
            return View(model);
        }

        TempData["SuccessMessage"] = $"'{model.VaccineName.Trim()}' aşı kaydı güncellendi.";
        return RedirectToAction(nameof(Pet), new { id = model.PetId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _vaccinationService.DeleteAsync(id);
        if (!result.Succeeded)
        {
            TempData["ErrorMessage"] = result.ErrorMessage;
            return RedirectToAction(nameof(Index));
        }

        TempData["InfoMessage"] = "Aşı kaydı silindi.";
        return RedirectToAction(nameof(Pet), new { id = result.Data });
    }

    private string GetCurrentUserId() =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("Oturum açmış veteriner kimliği okunamadı.");
}

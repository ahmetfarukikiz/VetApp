using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetApp.Enums;
using VetApp.Models.ViewModels.Pets;
using VetApp.Services;

namespace VetApp.Controllers;

[Authorize(Roles = Roles.Member)]
public class PetsController : Controller
{
    private readonly PetService _petService;

    public PetsController(PetService petService)
    {
        _petService = petService;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var pets = await _petService.GetMemberPetsAsync(GetCurrentUserId());
        return View(pets);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var pet = await _petService.GetPetDetailsAsync(id, GetCurrentUserId());
        if (pet is null)
            return NotFound();

        return View(pet);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var model = await _petService.BuildCreateFormAsync();
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PetFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await _petService.PopulateSpeciesOptionsAsync(model);
            return View(model);
        }

        var result = await _petService.CreateAsync(GetCurrentUserId(), model);
        if (!result.Succeeded)
        {
            await _petService.PopulateSpeciesOptionsAsync(model);
            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
            return View(model);
        }

        TempData["SuccessMessage"] = $"'{model.Name.Trim()}' başarıyla hayvanlarınıza eklendi.";
        return RedirectToAction(nameof(Details), new { id = result.Data });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var model = await _petService.GetForEditAsync(id, GetCurrentUserId());
        if (model is null)
            return NotFound();

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, PetFormViewModel model)
    {
        if (id != model.Id)
            return NotFound();

        var ownerId = GetCurrentUserId();

        if (!ModelState.IsValid)
        {
            var existing = await _petService.GetForEditAsync(id, ownerId);
            if (existing is null)
                return NotFound();

            model.ExistingPhotoPath = existing.ExistingPhotoPath;
            model.AvailableSpecies = existing.AvailableSpecies;
            return View(model);
        }

        var result = await _petService.UpdateAsync(ownerId, model);
        if (!result.Succeeded)
        {
            var existing = await _petService.GetForEditAsync(id, ownerId);
            if (existing is null)
                return NotFound();

            model.ExistingPhotoPath = existing.ExistingPhotoPath;
            model.AvailableSpecies = existing.AvailableSpecies;
            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
            return View(model);
        }

        TempData["SuccessMessage"] = $"'{model.Name.Trim()}' bilgileri güncellendi.";
        return RedirectToAction(nameof(Details), new { id = model.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _petService.DeleteAsync(id, GetCurrentUserId());
        if (!result.Succeeded)
        {
            TempData["ErrorMessage"] = result.ErrorMessage;
            return RedirectToAction(nameof(Index));
        }

        TempData["SuccessMessage"] = result.Data;
        return RedirectToAction(nameof(Index));
    }

    private string GetCurrentUserId() =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("Oturum açmış kullanıcı kimliği okunamadı.");
}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetApp.Enums;
using VetApp.Models.ViewModels.Admin;
using VetApp.Services;

namespace VetApp.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = Roles.Admin)]
public class ServiceCatalogController : Controller
{
    private readonly ServiceCatalogService _serviceCatalog;

    public ServiceCatalogController(ServiceCatalogService serviceCatalog)
    {
        _serviceCatalog = serviceCatalog;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var services = await _serviceCatalog.GetAllAsync();
        return View(services);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var model = await _serviceCatalog.BuildCreateFormAsync();
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ClinicServiceFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await _serviceCatalog.PopulateSpeciesOptionsAsync(model);
            return View(model);
        }

        var result = await _serviceCatalog.CreateAsync(model);
        if (!result.Succeeded)
        {
            await _serviceCatalog.PopulateSpeciesOptionsAsync(model);
            ModelState.AddModelError(nameof(model.Name), result.ErrorMessage!);
            return View(model);
        }

        TempData["SuccessMessage"] = $"'{model.Name.Trim()}' hizmeti başarıyla eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var model = await _serviceCatalog.GetForEditAsync(id);
        if (model is null)
            return NotFound();

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(ClinicServiceFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await _serviceCatalog.PopulateSpeciesOptionsAsync(model);
            return View(model);
        }

        var result = await _serviceCatalog.UpdateAsync(model);
        if (!result.Succeeded)
        {
            await _serviceCatalog.PopulateSpeciesOptionsAsync(model);
            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
            return View(model);
        }

        TempData["SuccessMessage"] = $"'{model.Name.Trim()}' hizmeti güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _serviceCatalog.DeleteAsync(id);
        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] =
            result.Succeeded ? result.Data : result.ErrorMessage;

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Restore(int id)
    {
        var result = await _serviceCatalog.RestoreAsync(id);
        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] =
            result.Succeeded ? result.Data : result.ErrorMessage;

        return RedirectToAction(nameof(Index));
    }
}

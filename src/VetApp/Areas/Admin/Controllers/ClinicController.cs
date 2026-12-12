using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetApp.Enums;
using VetApp.Helpers;
using VetApp.Models.ViewModels.Admin;
using VetApp.Services;

namespace VetApp.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = Roles.Admin)]
public class ClinicController : Controller
{
    private readonly ClinicService _clinicService;

    public ClinicController(ClinicService clinicService)
    {
        _clinicService = clinicService;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var model = await _clinicService.GetClinicForEditAsync();
        if (model is null)
            return NotFound();

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(ClinicEditViewModel model)
    {
        foreach (var hour in model.WorkingHours)
        {
            hour.DayName = TurkishDayHelper.GetDayName(hour.DayOfWeek);
        }

        if (!ModelState.IsValid)
            return View(model);

        var result = await _clinicService.UpdateClinicAsync(model);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
            return View(model);
        }

        TempData["SuccessMessage"] = "Klinik bilgileri ve haftalık çalışma saatleri güncellendi.";
        return RedirectToAction(nameof(Index));
    }
}

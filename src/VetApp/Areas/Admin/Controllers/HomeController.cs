using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetApp.Enums;
using VetApp.Services;

namespace VetApp.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = Roles.Admin)]
public class HomeController : Controller
{
    private readonly ClinicSettingsService _clinicSettingsService;

    public HomeController(ClinicSettingsService clinicSettingsService)
    {
        _clinicSettingsService = clinicSettingsService;
    }

    public async Task<IActionResult> Index()
    {
        var summary = await _clinicSettingsService.GetAdminSummaryAsync();
        return View(summary);
    }
}

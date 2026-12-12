using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetApp.Enums;
using VetApp.Services;

namespace VetApp.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = Roles.Admin)]
public class HomeController : Controller
{
    private readonly ClinicService _clinicService;

    public HomeController(ClinicService clinicService)
    {
        _clinicService = clinicService;
    }

    public async Task<IActionResult> Index()
    {
        var summary = await _clinicService.GetAdminSummaryAsync();
        return View(summary);
    }
}

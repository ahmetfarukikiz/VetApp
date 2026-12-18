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
    private readonly ReportService _reportService;

    public HomeController(
        ClinicSettingsService clinicSettingsService,
        ReportService reportService)
    {
        _clinicSettingsService = clinicSettingsService;
        _reportService = reportService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(DateOnly? fromDate = null, DateOnly? toDate = null)
    {
        if (fromDate.HasValue && toDate.HasValue && fromDate > toDate)
        {
            TempData["ErrorMessage"] = "Başlangıç tarihi bitiş tarihinden sonra olamaz.";
            return RedirectToAction(nameof(Index));
        }

        var summary = await _clinicSettingsService.GetAdminSummaryAsync();
        summary.RevenueReport = await _reportService.GetRevenueReportAsync(fromDate, toDate);
        return View(summary);
    }
}

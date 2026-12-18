using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetApp.Enums;
using VetApp.Services;

namespace VetApp.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = Roles.Admin)]
public class AppointmentsController : Controller
{
    private readonly AppointmentService _appointmentService;

    public AppointmentsController(AppointmentService appointmentService)
    {
        _appointmentService = appointmentService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        AppointmentStatus? status = null,
        int? veterinarianProfileId = null,
        DateOnly? fromDate = null,
        DateOnly? toDate = null,
        string? search = null)
    {
        var model = await _appointmentService.GetAdminAppointmentsAsync(
            status, veterinarianProfileId, fromDate, toDate, search);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var model = await _appointmentService.GetAdminAppointmentDetailsAsync(id);
        if (model is null)
            return NotFound();

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id, string? returnTo = null)
    {
        var result = await _appointmentService.ApproveByAdminAsync(id);
        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] =
            result.Succeeded ? "Randevu onaylandı." : result.ErrorMessage;

        return RedirectAfterAction(id, returnTo);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id, string? reason = null, string? returnTo = null)
    {
        var result = await _appointmentService.RejectByAdminAsync(id, reason);
        TempData[result.Succeeded ? "InfoMessage" : "ErrorMessage"] =
            result.Succeeded ? "Randevu reddedildi." : result.ErrorMessage;

        return RedirectAfterAction(id, returnTo);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id, string? reason = null, string? returnTo = null)
    {
        var result = await _appointmentService.CancelByAdminAsync(id, reason);
        TempData[result.Succeeded ? "InfoMessage" : "ErrorMessage"] =
            result.Succeeded ? "Randevu iptal edildi." : result.ErrorMessage;

        return RedirectAfterAction(id, returnTo);
    }

    private IActionResult RedirectAfterAction(int id, string? returnTo) =>
        string.Equals(returnTo, "details", StringComparison.OrdinalIgnoreCase)
            ? RedirectToAction(nameof(Details), new { id })
            : RedirectToAction(nameof(Index));
}

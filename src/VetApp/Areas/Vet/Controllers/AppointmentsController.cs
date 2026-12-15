using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetApp.Enums;
using VetApp.Services;

namespace VetApp.Areas.Vet.Controllers;

[Area("Vet")]
[Authorize(Roles = Roles.Veterinarian)]
public class AppointmentsController : Controller
{
    private readonly AppointmentService _appointmentService;

    public AppointmentsController(AppointmentService appointmentService)
    {
        _appointmentService = appointmentService;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var model = await _appointmentService.GetVetAppointmentsAsync(GetCurrentUserId());
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var model = await _appointmentService.GetVetAppointmentDetailsAsync(id, GetCurrentUserId());
        if (model is null)
            return NotFound();

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id, string? returnTo = null)
    {
        var result = await _appointmentService.ApproveByVetAsync(id, GetCurrentUserId());
        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] =
            result.Succeeded ? "Randevu onaylandı." : result.ErrorMessage;

        return RedirectAfterAction(id, returnTo);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id, string? reason = null, string? returnTo = null)
    {
        var result = await _appointmentService.RejectByVetAsync(id, GetCurrentUserId(), reason);
        TempData[result.Succeeded ? "InfoMessage" : "ErrorMessage"] =
            result.Succeeded ? "Randevu reddedildi." : result.ErrorMessage;

        return RedirectAfterAction(id, returnTo);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Complete(int id, string examinationNotes, string? returnTo = null)
    {
        var result = await _appointmentService.CompleteByVetAsync(id, GetCurrentUserId(), examinationNotes);
        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] =
            result.Succeeded ? "Randevu tamamlandı ve muayene notu kaydedildi." : result.ErrorMessage;

        return RedirectAfterAction(id, returnTo);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkNoShow(int id, string? reason = null, string? returnTo = null)
    {
        var result = await _appointmentService.MarkNoShowByVetAsync(id, GetCurrentUserId(), reason);
        TempData[result.Succeeded ? "InfoMessage" : "ErrorMessage"] =
            result.Succeeded ? "Randevu 'Gelmedi (No-Show)' olarak kapatıldı." : result.ErrorMessage;

        return RedirectAfterAction(id, returnTo);
    }

    private IActionResult RedirectAfterAction(int id, string? returnTo) =>
        string.Equals(returnTo, "details", StringComparison.OrdinalIgnoreCase)
            ? RedirectToAction(nameof(Details), new { id })
            : RedirectToAction(nameof(Index));

    private string GetCurrentUserId() =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("Oturum açmış veteriner kimliği okunamadı.");
}

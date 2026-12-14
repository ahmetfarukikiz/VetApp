using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetApp.Enums;
using VetApp.Models.ViewModels.Appointments;
using VetApp.Services;

namespace VetApp.Controllers;

[Authorize(Roles = Roles.Member)]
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
        var model = await _appointmentService.GetMemberAppointmentsAsync(GetCurrentUserId());
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var model = await _appointmentService.GetMemberAppointmentDetailsAsync(id, GetCurrentUserId());
        if (model is null)
            return NotFound();

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? vetId = null, int? serviceId = null, int? petId = null)
    {
        var model = await _appointmentService.BuildCreateFormAsync(
            GetCurrentUserId(),
            preselectedVetId: vetId,
            preselectedServiceId: serviceId,
            preselectedPetId: petId);

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateAppointmentViewModel model)
    {
        var ownerId = GetCurrentUserId();

        if (!ModelState.IsValid)
        {
            await _appointmentService.PopulateBookingOptionsAsync(ownerId, model);
            return View(model);
        }

        var result = await _appointmentService.CreateAppointmentAsync(
            ownerId,
            model.PetId!.Value,
            model.ServiceId!.Value,
            model.VeterinarianProfileId!.Value,
            model.AppointmentDate,
            model.StartTime,
            model.OwnerNotes);

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
            await _appointmentService.PopulateBookingOptionsAsync(ownerId, model);
            return View(model);
        }

        TempData["SuccessMessage"] = "Randevu talebiniz oluşturuldu ve onay bekliyor. Onaylandığında durum burada güncellenecektir.";
        return RedirectToAction(nameof(Details), new { id = result.Data });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id, string? reason = null)
    {
        var result = await _appointmentService.CancelByMemberAsync(id, GetCurrentUserId(), reason);
        if (!result.Succeeded)
        {
            TempData["ErrorMessage"] = result.ErrorMessage;
            return RedirectToAction(nameof(Index));
        }

        TempData["InfoMessage"] = "Randevunuz iptal edildi ve geçmiş randevular listenize taşındı.";
        return RedirectToAction(nameof(Index));
    }

    private string GetCurrentUserId() =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("Oturum açmış kullanıcı kimliği okunamadı.");
}

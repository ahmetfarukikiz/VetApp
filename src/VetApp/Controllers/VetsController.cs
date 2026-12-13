using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetApp.Services;

namespace VetApp.Controllers;

[AllowAnonymous]
public class VetsController : Controller
{
    private readonly PublicVetService _vetService;

    public VetsController(PublicVetService vetService)
    {
        _vetService = vetService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        string? search,
        int? specialtyId,
        int? serviceId,
        DayOfWeek? dayOfWeek,
        TimeOnly? time)
    {
        var model = await _vetService.BuildDirectoryAsync(search, specialtyId, serviceId, dayOfWeek, time);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var model = await _vetService.GetVetDetailsAsync(id);
        if (model is null)
            return NotFound();

        return View(model);
    }
}

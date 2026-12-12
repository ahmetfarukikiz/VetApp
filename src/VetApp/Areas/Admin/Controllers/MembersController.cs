using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetApp.Enums;
using VetApp.Services;

namespace VetApp.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = Roles.Admin)]
public class MembersController : Controller
{
    private readonly MemberAdminService _memberService;

    public MembersController(MemberAdminService memberService)
    {
        _memberService = memberService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? search)
    {
        ViewData["Search"] = search;
        var members = await _memberService.GetAllMembersAsync(search);
        return View(members);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string id)
    {
        var result = await _memberService.DeleteMemberAsync(id);
        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Succeeded
            ? "Üye hesabı pasife alındı, aktif randevuları iptal edildi ve geçmiş veriler korundu."
            : result.ErrorMessage;

        return RedirectToAction(nameof(Index));
    }
}

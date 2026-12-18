using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetApp.Enums;
using VetApp.Models.ViewModels.Tokens;
using VetApp.Services;

namespace VetApp.Controllers;

[Authorize(Roles = Roles.Member)]
public class TokensController : Controller
{
    private readonly TokenService _tokenService;

    public TokensController(TokenService tokenService)
    {
        _tokenService = tokenService;
    }

    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var model = await BuildIndexViewModelAsync(new CreateTokenFormModel());
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind(Prefix = "NewTokenForm")] CreateTokenFormModel form)
    {
        if (!ModelState.IsValid)
        {
            var invalidModel = await BuildIndexViewModelAsync(form);
            return View(nameof(Index), invalidModel);
        }

        var result = await _tokenService.CreateTokenAsync(CurrentUserId, form.Name);
        if (!result.Succeeded)
        {
            ModelState.AddModelError("NewTokenForm.Name", result.ErrorMessage!);
            var failedModel = await BuildIndexViewModelAsync(form);
            return View(nameof(Index), failedModel);
        }

        TempData["NewlyCreatedRawToken"] = result.Data!.RawToken;
        TempData["NewlyCreatedTokenName"] = result.Data.Name;
        TempData["SuccessMessage"] = "Erişim anahtarınız oluşturuldu. Aşağıdaki kutudan kopyalayabilirsiniz.";

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Revoke(int id)
    {
        var result = await _tokenService.RevokeTokenAsync(CurrentUserId, id);
        if (result.Succeeded)
        {
            TempData["SuccessMessage"] = "Erişim anahtarı iptal edildi.";
        }
        else
        {
            TempData["ErrorMessage"] = result.ErrorMessage;
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task<TokensIndexViewModel> BuildIndexViewModelAsync(CreateTokenFormModel form)
    {
        return new TokensIndexViewModel
        {
            Tokens = await _tokenService.GetUserTokensAsync(CurrentUserId),
            NewTokenForm = form,
            NewlyCreatedRawToken = TempData["NewlyCreatedRawToken"] as string,
            NewlyCreatedTokenName = TempData["NewlyCreatedTokenName"] as string,
            McpEndpointUrl = $"{Request.Scheme}://{Request.Host}/mcp"
        };
    }
}

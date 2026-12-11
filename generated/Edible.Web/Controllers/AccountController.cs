// HARIA-WEB GENERATED sha256:f3fb0faae2195ed39c7d6c5f100fef66eaf7ee2a8bb56ed5d4bba702936d456c
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Edible.Web.Assemblers;
using Edible.Web.Utils.Security;
using Edible.Web.ViewModels;

namespace Edible.Web.Controllers;

public sealed class AccountController : Controller
{
    private readonly Edible.Application.Services.UsuarioService _userService;
    private readonly Edible.Application.Abstractions.IUnitOfWorkFactory _userRepository;

    public AccountController(Edible.Application.Services.UsuarioService userService,
        Edible.Application.Abstractions.IUnitOfWorkFactory userRepository)
    {
        _userService = userService;
        _userRepository = userRepository;
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Login(string? returnUrl = null) =>
        View(new LoginViewModel { ReturnUrl = returnUrl });

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        await using var unitOfWork = _userRepository.Create();
        var entity = await unitOfWork.UsuarioRepository.ReadByEmailAsync(model.Email);
        if (entity is null &&
            int.TryParse(model.Email, System.Globalization.NumberStyles.None,
                System.Globalization.CultureInfo.InvariantCulture, out var legacyId))
        {
            entity = await unitOfWork.UsuarioRepository.ReadAsync(legacyId);
        }

        if (entity is null || string.IsNullOrWhiteSpace(await _userService.LoginAsync(entity.Id, model.Password)))
        {
            ModelState.AddModelError(string.Empty, "Credenciales incorrectas.");
            return View(model);
        }
        var user = UsuarioAssembler.ToViewModel(entity);

        await HariaWebAuthentication.SignInAsync(HttpContext, "Usuario", entity.Id, entity);
        HttpContext.Session.SetUser(user);

        return Url.IsLocalUrl(model.ReturnUrl)
            ? LocalRedirect(model.ReturnUrl!)
            : RedirectToAction("Index", "Home");
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        HttpContext.Session.ClearClasses();
        return RedirectToAction("Login");
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult AccessDenied() => View();
}

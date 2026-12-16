// Archivo parcial independiente (no lo regenera HARIA): acceso directo al perfil propio.
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Edible.Web.Utils.Security;

namespace Edible.Web.Controllers;

public partial class UsuarioController
{
    /// <summary>
    /// "Mi perfil": redirige al Details del usuario autenticado (funciona igual para Usuario y Chef,
    /// porque Chef : Usuario y comparten Id). La autorización de clase ya exige sesión.
    /// </summary>
    [HttpGet]
    public IActionResult Perfil()
    {
        var id = User.GetUsuarioId();
        if (id is null) return Challenge();
        return RedirectToAction(nameof(Details), new { id });
    }

    /// <summary>
    /// Perfil público de un usuario o chef: información visible, recetas y comentarios publicados.
    /// Los perfiles privados solo pueden abrirse desde la cuenta propia o por un Administrador.
    /// </summary>
    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> PerfilPublico(int id)
    {
        var perfil = await UsuarioWebSupport.BuildPerfilAsync(
            HttpContext.RequestServices,
            id,
            incluirPrivado: User.CanManageUsuario(id),
            viewerId: User.GetUsuarioId());
        if (perfil is null) return NotFound();
        if (!perfil.Publico && !User.CanManageUsuario(id)) return Forbid();
        return View(perfil);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Seguir(int id)
    {
        if (User.GetUsuarioId() is not int followerId) return Challenge();
        if (followerId == id) return BadRequest();

        await using var unitOfWork = _formUnitOfWorkFactory.Create();
        var perfil = await unitOfWork.UsuarioRepository.ReadAsync(id);
        if (perfil is null) return NotFound();
        if (!perfil.Publico) return Forbid();

        await unitOfWork.UsuarioRepository.FollowAsync(followerId, id);
        TempData["Success"] = $"Ahora sigues a {perfil.Name}.";
        return RedirectToAction(nameof(PerfilPublico), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DejarDeSeguir(int id)
    {
        if (User.GetUsuarioId() is not int followerId) return Challenge();
        if (followerId == id) return BadRequest();

        await using var unitOfWork = _formUnitOfWorkFactory.Create();
        await unitOfWork.UsuarioRepository.UnfollowAsync(followerId, id);
        TempData["Success"] = "Has dejado de seguir este perfil.";
        return RedirectToAction(nameof(PerfilPublico), new { id });
    }
}

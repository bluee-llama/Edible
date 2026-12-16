using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Edible.Web.Controllers;

public partial class RecetaController
{
    [HttpGet]
    public async Task<IActionResult> Guardadas()
    {
        if (RecetaWebSupport.CurrentUserId(User) is not int usuarioId) return Challenge();

        await using var unitOfWork = _formUnitOfWorkFactory.Create();
        var recetas = await unitOfWork.RecetaRepository.ReadGuardadasAsync(usuarioId);
        ViewData["Title"] = "Recetas guardadas";
        ViewData["EmptyMessage"] = "Aún no has guardado ninguna receta. Explora recetas y pulsa el marcador para guardarlas aquí.";
        ViewData["Mode"] = "Guardadas";
        return View("MisRecetas", recetas.Select(UsuarioWebSupport.ToResumen).ToList());
    }

    [HttpGet]
    [Authorize(Roles = "Chef,Administrador")]
    public async Task<IActionResult> MisRecetas()
    {
        if (RecetaWebSupport.CurrentUserId(User) is not int usuarioId) return Challenge();

        var recetas = (await _recetaService.ReadAllAsync())
            .Where(receta => receta.Chef?.Id == usuarioId)
            .OrderByDescending(receta => receta.Id)
            .Select(UsuarioWebSupport.ToResumen)
            .ToList();
        ViewData["Title"] = "Mis recetas";
        ViewData["EmptyMessage"] = "Aún no has publicado recetas.";
        return View(recetas);
    }
}

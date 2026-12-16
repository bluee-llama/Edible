using Edible.Domain.Entities;
using Edible.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Edible.Web.Controllers;

public partial class UsuarioController
{
    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> BuscarPerfiles(string? q)
    {
        var query = (q ?? string.Empty).Trim();
        var model = new BuscarPerfilesViewModel
        {
            Query = query,
            QueryTooLong = query.Length > 60,
            HasSearched = query.Length >= 2 && query.Length <= 60
        };

        if (model.HasSearched)
        {
            await using var unitOfWork = _formUnitOfWorkFactory.Create();
            var perfiles = await unitOfWork.UsuarioRepository.SearchProfilesAsync(query);
            model.Resultados = perfiles.Select(usuario => new PerfilEncontradoViewModel
            {
                Id = usuario.Id,
                Nombre = usuario.Name,
                Descripcion = usuario.Publico ? usuario.Descripcion ?? string.Empty : string.Empty,
                FotoPerfil = usuario.FotoPerfil,
                EsChef = usuario.Publico && usuario is Chef,
                Publico = usuario.Publico
            }).ToList();
        }

        return View(model);
    }
}

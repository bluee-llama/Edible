// HARIA-WEB MVC managed manual-controller
/*PROTECTED REGION ID(NeveraController_manual_usings) ENABLED START*/
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Edible.Domain.Entities;
using Edible.Application.Services;
using Edible.Application.Exceptions;
using Edible.Web.Assemblers;
using Edible.Web.ViewModels;

using Edible.Domain.Enums;
/*PROTECTED REGION END*/

namespace Edible.Web.Controllers;

// Class-level authorization applies to both partial files.
// [Authorize(Roles = "Admin")]
/*PROTECTED REGION ID(NeveraController_manual_class_attributes) ENABLED START*/
// Class-level authorization applies to both partial files.
// La autorización de clase ([Authorize(Roles = "Usuario,Chef,Administrador")]) está en NeveraController.cs.
/*PROTECTED REGION END*/
public partial class NeveraController
{
    private const string RolAdministrador = "Administrador";

    private bool IsAdministrador => User.IsInRole(RolAdministrador);

    private int? CurrentUserId =>
        Edible.Web.Utils.Security.HariaWebUserExtensions.GetUsuarioId(User);

    // ------------------------------------------------------------------
    // RecorrerListaCompra (CustomTransaction)
    // ------------------------------------------------------------------

    [HttpGet]
    public async Task<IActionResult> RecorrerListaCompra(int? usuarioId = null)
    {
        var model = new RecorrerListaCompraViewModel
        {
            UsuarioId = IsAdministrador ? (usuarioId ?? CurrentUserId) : CurrentUserId
        };
        await LoadRecorrerListaOptionsAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    /*PROTECTED REGION ID(NeveraController_RecorrerListaCompra_POST_attributes) START*/
    /*PROTECTED REGION END*/
    public async Task<IActionResult> RecorrerListaCompra(int p_usuario_oid)
    {
    /*PROTECTED REGION ID(NeveraController_RecorrerListaCompra_POST_body) ENABLED START*/

        if (!IsAdministrador)
        {
            if (CurrentUserId is not int currentId) return Challenge();
            if (p_usuario_oid > 0 && p_usuario_oid != currentId) return Forbid();
            p_usuario_oid = currentId;
        }

        if (!ModelState.IsValid || p_usuario_oid <= 0)
        {
            TempData["Error"] = "Debes seleccionar un usuario válido para volcar su lista de la compra.";
            return RedirectToAction(nameof(RecorrerListaCompra));
        }

        var productosVolcados = 0;
        var volcadoCompletado = false;
        try
        {
            await using (var formUnitOfWork = _formUnitOfWorkFactory.Create())
            {
                var listaUsuario = (await formUnitOfWork.ListaCompraRepository.ReadAllAsync())
                    .FirstOrDefault(lista => lista.Usuario?.Id == p_usuario_oid);
                var ingredientesCompra = await formUnitOfWork.IngredienteCompraRepository.ReadAllAsync();
                productosVolcados = ingredientesCompra.Count(item =>
                    listaUsuario is not null &&
                    item.ListaCompra?.Id == listaUsuario.Id &&
                    item.Comprado);
            }

            await using var unitOfWork = _useCaseUnitOfWorkFactory.Create();
            var useCase = new Edible.Application.UseCases.Nevera.NeveraUseCase(unitOfWork);
            var nevera = await useCase.RecorrerListaCompraAsync(p_usuario_oid);
            if (IsAdministrador)
            {
                TempData["Success"] = $"Se han volcado {productosVolcados} productos a la nevera #{nevera.Id} y se han eliminado de la lista de la compra.";
            }
            else
            {
                volcadoCompletado = true;
                TempData["Success"] = $"Se han volcado {productosVolcados} productos a tu nevera.";
            }
        }
        catch (ModelException error)
        {
            TempData["Error"] = error.InnerException?.Message ?? error.Message;
        }

        if (volcadoCompletado)
            return RedirectToAction("Index", "IngredienteNevera");

        return RedirectToAction(nameof(RecorrerListaCompra), IsAdministrador ? new { usuarioId = p_usuario_oid } : null);
    /*PROTECTED REGION END*/
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> VolcarSeleccionados([FromForm] int[]? ids)
    {
        if (IsAdministrador) return Forbid();
        if (CurrentUserId is not int usuarioId) return Challenge();
        if (ids is null || ids.Length == 0 || ids.Any(id => id <= 0) || ids.Distinct().Count() != ids.Length)
        {
            TempData["Error"] = "Selecciona productos válidos para volcar a la nevera.";
            return RedirectToAction("Index", "IngredienteCompra");
        }

        try
        {
            await using var unitOfWork = _useCaseUnitOfWorkFactory.Create();
            var useCase = new Edible.Application.UseCases.Nevera.NeveraUseCase(unitOfWork);
            await useCase.RecorrerListaCompraAsync(usuarioId, ids);
            TempData["Success"] = $"Se han volcado {ids.Length} productos seleccionados a tu nevera.";
            return RedirectToAction("Index", "IngredienteNevera");
        }
        catch (ModelException error)
        {
            TempData["Error"] = error.InnerException?.Message ?? error.Message;
            return RedirectToAction("Index", "IngredienteCompra");
        }
    }

    [HttpGet]
    public IActionResult VolcadoCompletado()
    {
        if (TempData["VolcadoCompletado"] is not true)
            return RedirectToAction(nameof(RecorrerListaCompra));

        return View();
    }

    private async Task LoadRecorrerListaOptionsAsync(RecorrerListaCompraViewModel model)
    {
        await using var unitOfWork = _formUnitOfWorkFactory.Create();
        var usuarios = (await unitOfWork.UsuarioRepository.ReadAllAsync())
            .OrderBy(u => u.Name)
            .ToList();

        if (!IsAdministrador && CurrentUserId is int uid)
        {
            usuarios = usuarios.Where(u => u.Id == uid).ToList();
            model.UsuarioId = uid;
        }
        else if (model.UsuarioId is null || !usuarios.Any(u => u.Id == model.UsuarioId))
        {
            model.UsuarioId = usuarios.FirstOrDefault()?.Id;
        }

        model.UsuarioOptions = usuarios
            .Select(u => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem
            {
                Value = u.Id.ToString(System.Globalization.CultureInfo.InvariantCulture),
                Text = $"{u.Name} (#{u.Id})"
            }).ToList();

        if (model.UsuarioId is int selectedUserId)
        {
            var usuario = usuarios.FirstOrDefault(u => u.Id == selectedUserId);
            model.UsuarioNombre = usuario?.Name;
            var neveraId = usuario?.Nevera?.Id;
            var listaId = usuario?.ListaCompra?.Id;

            if (listaId is int lid)
            {
                var itemsCompra = await unitOfWork.IngredienteCompraRepository.ReadAllAsync();
                var comprasUsuario = itemsCompra
                    .Where(i => i.ListaCompra?.Id == lid)
                    .OrderBy(i => i.IngredienteCatalogo?.Nombre)
                    .ThenBy(i => i.Id)
                    .ToList();

                var stockNevera = neveraId is int compraNeveraId
                    ? (await unitOfWork.IngredienteNeveraRepository.ReadAllAsync())
                        .Where(i => i.Nevera?.Id == compraNeveraId)
                        .ToList()
                    : new List<Edible.Domain.Entities.IngredienteNevera>();

                model.ItemsListaCompra = BuildCompraSummaries(comprasUsuario, stockNevera);
                model.ItemsNevera = stockNevera
                    .OrderBy(i => i.FechaCaducidad)
                    .Select(i => new RecorrerListaCompraViewModel.ItemNeveraResumen(
                        i.Id,
                        i.IngredienteCatalogo?.Nombre ?? $"#{i.Id}",
                        i.Cantidad,
                        i.IngredienteCatalogo?.UnidadMedida ?? Edible.Domain.UnidadMedidaIngrediente.Gramos,
                        i.FechaCaducidad))
                    .ToList();
            }
        }
    }

    private static List<RecorrerListaCompraViewModel.ItemCompraResumen> BuildCompraSummaries(
        List<IngredienteCompra> compras,
        List<IngredienteNevera> stockNevera)
    {
        var hoy = DateTime.Today;
        var cantidadesProyectadas = new Dictionary<int, int>();
        var nuevosPorIngrediente = new Dictionary<int, int>();

        return compras.Select(compra =>
        {
            string? efectoPrevisto = null;
            if (compra.Comprado)
            {
                var ingredienteId = compra.IngredienteCatalogo?.Id;
                var existente = ingredienteId is int id
                    ? stockNevera
                        .Where(item => item.IngredienteCatalogo?.Id == id && item.FechaCaducidad.Date >= hoy)
                        .OrderByDescending(item => item.FechaCaducidad)
                        .FirstOrDefault()
                    : null;

                if (existente is not null)
                {
                    var cantidadActual = cantidadesProyectadas.TryGetValue(existente.Id, out var proyectada)
                        ? proyectada
                        : existente.Cantidad;
                    var total = cantidadActual + compra.Cantidad;
                    cantidadesProyectadas[existente.Id] = total;
                    efectoPrevisto = $"+{compra.Cantidad} → total {total}";
                }
                else if (ingredienteId is int idNuevo && nuevosPorIngrediente.TryGetValue(idNuevo, out var cantidadNueva))
                {
                    var total = cantidadNueva + compra.Cantidad;
                    nuevosPorIngrediente[idNuevo] = total;
                    efectoPrevisto = $"+{compra.Cantidad} → total {total}";
                }
                else
                {
                    if (ingredienteId is int idSinStock)
                        nuevosPorIngrediente[idSinStock] = compra.Cantidad;
                    efectoPrevisto = $"Nuevo · caduca {hoy.AddDays(7):dd/MM/yyyy}";
                }
            }

            return new RecorrerListaCompraViewModel.ItemCompraResumen(
                compra.Id,
                compra.IngredienteCatalogo?.Nombre ?? $"#{compra.Id}",
                compra.Cantidad,
                compra.IngredienteCatalogo?.UnidadMedida ?? Edible.Domain.UnidadMedidaIngrediente.Gramos,
                compra.Comprado,
                efectoPrevisto);
        }).ToList();
    }
}

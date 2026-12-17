// HARIA-WEB MVC managed manual-controller
/*PROTECTED REGION ID(IngredienteCompraController_manual_usings) ENABLED START*/
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Edible.Domain.Entities;
using Edible.Application.Services;
using Edible.Application.Exceptions;
using Edible.Web.Assemblers;

using Edible.Domain.Enums;
/*PROTECTED REGION END*/

namespace Edible.Web.Controllers;

// Class-level authorization applies to both partial files.
// [Authorize(Roles = "Admin")]
/*PROTECTED REGION ID(IngredienteCompraController_manual_class_attributes) ENABLED START*/
// Class-level authorization applies to both partial files.
// La autorización de clase ([Authorize(Roles = "Usuario,Chef,Administrador")]) está en IngredienteCompraController.cs.
/*PROTECTED REGION END*/
public partial class IngredienteCompraController
{
    private const string RolAdministrador = "Administrador";

    private bool IsAdministrador => User.IsInRole(RolAdministrador);

    private int? CurrentUserId =>
        Edible.Web.Utils.Security.HariaWebUserExtensions.GetUsuarioId(User);

    private bool IsAjaxRequest =>
        Request.Headers["X-Requested-With"] == "XMLHttpRequest";

    private async Task<(int? NeveraId, int? ListaCompraId)> GetCurrentUserNeveraAndListaAsync(
        Edible.Application.Abstractions.IUnitOfWork? existingUow = null)
    {
        if (CurrentUserId is not int uid) return (null, null);
        if (existingUow is not null)
        {
            var neveras = await existingUow.NeveraRepository.ReadAllAsync();
            var listas = await existingUow.ListaCompraRepository.ReadAllAsync();
            return (
                neveras.FirstOrDefault(n => n.Usuario?.Id == uid)?.Id,
                listas.FirstOrDefault(l => l.Usuario?.Id == uid)?.Id);
        }

        await using var uow = _formUnitOfWorkFactory.Create();
        var todasNeveras = await uow.NeveraRepository.ReadAllAsync();
        var todasListas = await uow.ListaCompraRepository.ReadAllAsync();
        return (
            todasNeveras.FirstOrDefault(n => n.Usuario?.Id == uid)?.Id,
            todasListas.FirstOrDefault(l => l.Usuario?.Id == uid)?.Id);
    }

    private async Task<bool> CanAccessCompraItemAsync(
        IngredienteCompra entity,
        Edible.Application.Abstractions.IUnitOfWork? existingUow = null)
    {
        if (IsAdministrador) return true;
        if (entity.ListaCompra?.Usuario?.Id is int ownerId) return ownerId == CurrentUserId;
        var (_, myListaId) = await GetCurrentUserNeveraAndListaAsync(existingUow);
        return myListaId is not null && entity.ListaCompra?.Id == myListaId;
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarcarTodosComprados()
    {
        if (IsAdministrador) return Forbid();
        if (CurrentUserId is not int usuarioId) return Challenge();

        try
        {
            await using var unitOfWork = _formUnitOfWorkFactory.Create();
            var service = new IngredienteCompraService(unitOfWork);
            var total = await service.MarcarTodosCompradosAsync(usuarioId);
            TempData[total > 0 ? "Success" : "Warning"] = total > 0
                ? $"Se han marcado {total} productos como comprados."
                : "No hay productos pendientes en tu lista de la compra.";
        }
        catch (ModelException error)
        {
            TempData["Error"] = error.InnerException?.Message ?? error.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    /*PROTECTED REGION ID(IngredienteCompraController_MarcarComprado_POST_attributes) START*/
    /*PROTECTED REGION END*/
    public async Task<IActionResult> MarcarComprado(int p_oid)
    {
    /*PROTECTED REGION ID(IngredienteCompraController_MarcarComprado_POST_body) ENABLED START*/

        if (!ModelState.IsValid)
        {
            if (IsAjaxRequest)
                return BadRequest(new { ok = false, error = "Identificador de ingrediente de compra no válido." });

            TempData["Error"] = "Identificador de ingrediente de compra no válido.";
            return RedirectToAction(nameof(Index));
        }

        try
        {
            var entity = await _ingredienteCompraService.ReadOIDAsync(p_oid);
            if (entity is null) return NotFound();
            if (!await CanAccessCompraItemAsync(entity)) return Forbid();

            await _ingredienteCompraService.MarcarCompradoAsync(p_oid);
            if (IsAjaxRequest)
            {
                var (pendientes, comprados) = await GetVisibleCompraCountsAsync();
                return Json(new
                {
                    ok = true,
                    id = p_oid,
                    comprado = true,
                    nextAction = Url.Action(nameof(DesmarcarComprado)),
                    pendientes,
                    comprados
                });
            }

            TempData["Success"] = "Producto marcado como comprado.";
        }
        catch (ModelException error)
        {
            if (IsAjaxRequest)
                return BadRequest(new { ok = false, error = error.InnerException?.Message ?? error.Message });

            TempData["Error"] = error.InnerException?.Message ?? error.Message;
        }

        return RedirectToAction(nameof(Index));
    /*PROTECTED REGION END*/
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    /*PROTECTED REGION ID(IngredienteCompraController_DesmarcarComprado_POST_attributes) START*/
    /*PROTECTED REGION END*/
    public async Task<IActionResult> DesmarcarComprado(int p_oid)
    {
    /*PROTECTED REGION ID(IngredienteCompraController_DesmarcarComprado_POST_body) ENABLED START*/

        if (!ModelState.IsValid)
        {
            if (IsAjaxRequest)
                return BadRequest(new { ok = false, error = "Identificador de ingrediente de compra no válido." });

            TempData["Error"] = "Identificador de ingrediente de compra no válido.";
            return RedirectToAction(nameof(Index));
        }

        try
        {
            var entity = await _ingredienteCompraService.ReadOIDAsync(p_oid);
            if (entity is null) return NotFound();
            if (!await CanAccessCompraItemAsync(entity)) return Forbid();

            await _ingredienteCompraService.DesmarcarCompradoAsync(p_oid);
            if (IsAjaxRequest)
            {
                var (pendientes, comprados) = await GetVisibleCompraCountsAsync();
                return Json(new
                {
                    ok = true,
                    id = p_oid,
                    comprado = false,
                    nextAction = Url.Action(nameof(MarcarComprado)),
                    pendientes,
                    comprados
                });
            }

            TempData["Success"] = "Producto desmarcado como pendiente de compra.";
        }
        catch (ModelException error)
        {
            if (IsAjaxRequest)
                return BadRequest(new { ok = false, error = error.InnerException?.Message ?? error.Message });

            TempData["Error"] = error.InnerException?.Message ?? error.Message;
        }

        return RedirectToAction(nameof(Index));
    /*PROTECTED REGION END*/
    }

    private async Task<(int Pendientes, int Comprados)> GetVisibleCompraCountsAsync()
    {
        var entities = await _ingredienteCompraService.ReadAllAsync();
        if (!IsAdministrador)
        {
            var (_, listaId) = await GetCurrentUserNeveraAndListaAsync();
            entities = entities
                .Where(entity => listaId is not null && entity.ListaCompra?.Id == listaId)
                .ToList();
        }

        return (entities.Count(entity => !entity.Comprado), entities.Count(entity => entity.Comprado));
    }

    // ------------------------------------------------------------------
    // CambiarCantidad (+ / - directo en Mi Lista de la Compra)
    // ------------------------------------------------------------------

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CambiarCantidad(int p_oid, int delta)
    {
        var entity = await _ingredienteCompraService.ReadOIDAsync(p_oid);
        if (entity is null) return NotFound();
        if (!await CanAccessCompraItemAsync(entity)) return Forbid();

        var nuevaCantidad = Math.Max(1, entity.Cantidad + delta);
        var nombre = entity.IngredienteCatalogo?.Nombre ?? $"#{entity.Id}";

        try
        {
            await _ingredienteCompraService.ModifyAsync(
                p_oid,
                nuevaCantidad,
                default,
                entity.Comprado,
                entity.Nevera?.Id ?? 0,
                entity.ListaCompra?.Id ?? 0,
                entity.IngredienteCatalogo?.Id ?? 0);
            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                return Json(new { cantidad = nuevaCantidad });

            TempData["Success"] = $"Cantidad de «{nombre}» actualizada a {nuevaCantidad}.";
        }
        catch (ModelException error)
        {
            var message = error.InnerException?.Message ?? error.Message;
            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                return BadRequest(new { message });

            TempData["Error"] = message;
        }

        return RedirectToAction(nameof(Index));
    }

    // ------------------------------------------------------------------
    // DeleteMultiple (Guía de estilo pág. 26: selección y acciones en bloque)
    // ------------------------------------------------------------------

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteMultiple(int[] ids)
    {
        if (ids is null || ids.Length == 0)
        {
            TempData["Warning"] = "No has seleccionado ningún producto.";
            return RedirectToAction(nameof(Index));
        }

        var eliminados = 0;
        foreach (var id in ids.Distinct())
        {
            var entity = await _ingredienteCompraService.ReadOIDAsync(id);
            if (entity is null) continue;
            if (!await CanAccessCompraItemAsync(entity)) return Forbid();
            await _ingredienteCompraService.DestroyAsync(id);
            eliminados++;
        }

        TempData["Success"] = eliminados == 1
            ? "Producto eliminado de la lista."
            : $"{eliminados} productos eliminados de la lista.";

        return RedirectToAction(nameof(Index));
    }
}

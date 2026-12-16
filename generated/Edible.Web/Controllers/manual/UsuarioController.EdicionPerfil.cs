using Edible.Application.Abstractions;
using Edible.Domain.Enums;
using Edible.Web.Assemblers;
using Edible.Web.Utils.Files;
using Edible.Web.Utils.Security;
using Edible.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Edible.Web.Controllers;

public partial class UsuarioController
{
    [HttpGet]
    public async Task<IActionResult> EditarPerfil()
    {
        if (User.GetUsuarioId() is not int id) return Challenge();

        await using var unitOfWork = _formUnitOfWorkFactory.Create();
        var usuario = await unitOfWork.UsuarioRepository.ReadAsync(id);
        if (usuario is null) return NotFound();

        return View(new PerfilEditViewModel
        {
            Id = usuario.Id,
            Name = usuario.Name,
            Email = usuario.Email ?? string.Empty,
            Descripcion = usuario.Descripcion ?? string.Empty,
            Dieta = usuario.Dieta,
            Alergenos = usuario.Alergenos.Where(alergeno => alergeno != Alergenos.ninguno).ToList(),
            EsChef = usuario is Edible.Domain.Entities.Chef,
            Publico = usuario.Publico,
            FotoPerfil = usuario.FotoPerfil
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditarPerfil(int id, PerfilEditViewModel model)
    {
        if (User.GetUsuarioId() is not int currentUserId) return Challenge();
        if (id != currentUserId || model.Id != currentUserId) return Forbid();

        model.Name = (model.Name ?? string.Empty).Trim();
        model.Email = (model.Email ?? string.Empty).Trim();
        model.Alergenos = (model.Alergenos ?? new())
            .Where(alergeno => alergeno != Alergenos.ninguno)
            .Distinct()
            .ToList();

        await using var unitOfWork = _formUnitOfWorkFactory.Create();
        var usuario = await unitOfWork.UsuarioRepository.ReadAsync(currentUserId);
        if (usuario is null) return NotFound();

        var fotoAnterior = usuario.FotoPerfil;
        model.FotoPerfil = fotoAnterior;

        if (HariaWebAuthentication.IsReservedAdministratorName(model.Name) &&
            !string.Equals(usuario.Name, model.Name, StringComparison.OrdinalIgnoreCase))
            ModelState.AddModelError(nameof(model.Name), "Ese nombre está reservado. Elige otro.");

        if (!string.Equals(
                Edible.Domain.Entities.Usuario.NormalizeName(usuario.Name),
                Edible.Domain.Entities.Usuario.NormalizeName(model.Name),
                StringComparison.Ordinal) &&
            await unitOfWork.UsuarioRepository.NameExistsAsync(model.Name, currentUserId))
            ModelState.AddModelError(nameof(model.Name), "Ese nombre ya está en uso. Elige otro.");

        if (model.Alergenos.Any(alergeno => !Enum.IsDefined(typeof(Alergenos), alergeno)))
            ModelState.AddModelError(nameof(model.Alergenos), "Hay un alérgeno seleccionado que no es válido.");

        if (string.IsNullOrWhiteSpace(model.Descripcion))
            model.Descripcion = string.Empty;

        var existingEmail = await unitOfWork.UsuarioRepository.ReadByEmailAsync(model.Email);
        if (existingEmail is not null && existingEmail.Id != currentUserId)
            ModelState.AddModelError(nameof(model.Email), "Ya existe una cuenta con ese correo electrónico.");

        if (!ModelState.IsValid)
            return View(model);

        string? fotoNueva = null;
        try
        {
            if (model.FotoPerfilUpload is not null)
                await _files.ValidateAsync(model.FotoPerfilUpload, HttpContext.RequestAborted);
        }
        catch (InvalidDataException error)
        {
            ModelState.AddModelError(nameof(model.FotoPerfilUpload), error.Message);
            return View(model);
        }

        var transactionStarted = false;
        try
        {
            await unitOfWork.BeginTransactionAsync("MVC.Usuario.EditarPerfil");
            transactionStarted = true;

            if (model.FotoPerfilUpload is not null)
                fotoNueva = await _files.SaveAsync(model.FotoPerfilUpload, "Usuario", "FotoPerfil", currentUserId, HttpContext.RequestAborted);

            usuario.Name = model.Name;
            usuario.Email = model.Email;
            usuario.Descripcion = model.Descripcion;
            usuario.Dieta = model.Dieta;
            usuario.Alergenos = model.Alergenos;
            usuario.Publico = model.Publico;
            usuario.FotoPerfil = fotoNueva ?? (model.EliminarFotoPerfil ? null : fotoAnterior);

            await unitOfWork.UsuarioRepository.SaveAsync(usuario);
            await unitOfWork.ChefRepository.SetUsuarioChefStatusAsync(currentUserId, model.EsChef);
            if (!model.Publico)
                await unitOfWork.UsuarioRepository.RemoveFollowersAsync(currentUserId);

            await unitOfWork.CommitAsync();
        }
        catch (InvalidOperationException error)
        {
            if (transactionStarted) await unitOfWork.RollbackAsync();
            if (fotoNueva is not null) await _files.DeleteNewAsync(fotoNueva);
            ModelState.AddModelError(string.Empty, error.Message);
            return View(model);
        }
        catch (InvalidDataException error)
        {
            if (transactionStarted) await unitOfWork.RollbackAsync();
            if (fotoNueva is not null) await _files.DeleteNewAsync(fotoNueva);
            ModelState.AddModelError(nameof(model.FotoPerfilUpload), error.Message);
            return View(model);
        }
        catch (Exception error)
        {
            if (transactionStarted) await unitOfWork.RollbackAsync();
            if (error is OperationCanceledException) throw;
            if (fotoNueva is not null) await _files.DeleteNewAsync(fotoNueva);
            _logger.LogError(error, "Could not update profile {UsuarioId}.", currentUserId);
            ModelState.AddModelError(string.Empty, "No se han podido guardar los cambios del perfil.");
            return View(model);
        }

        if (fotoAnterior is not null && !string.Equals(fotoAnterior, usuario.FotoPerfil, StringComparison.Ordinal))
            await _files.DeleteReplacedAsync(fotoAnterior);

        await using (var refreshUnitOfWork = _formUnitOfWorkFactory.Create())
        {
            var updatedUser = await refreshUnitOfWork.UsuarioRepository.ReadAsync(currentUserId)
                ?? throw new InvalidOperationException("El usuario desapareció después de guardar el perfil.");
            await HariaWebAuthentication.SignInAsync(HttpContext, "Usuario", updatedUser.Id, updatedUser);
            HttpContext.Session.SetUser(UsuarioAssembler.ToViewModel(updatedUser));
        }

        TempData["Success"] = "Tu perfil se ha actualizado correctamente.";
        return RedirectToAction(nameof(Details), new { id = currentUserId });
    }

    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> ComprobarNombre(string? name, int? excludingId = null)
    {
        var candidate = (name ?? string.Empty).Trim();
        if (candidate.Length < 2 || candidate.Length > 60)
            return Json(new { available = false, message = "El nombre debe tener entre 2 y 60 caracteres." });
        var isCurrentReservedName = excludingId is int id && User.GetUsuarioId() == id &&
                                    HariaWebAuthentication.IsReservedAdministratorName(candidate);
        if (HariaWebAuthentication.IsReservedAdministratorName(candidate) && !isCurrentReservedName)
            return Json(new { available = false, message = "Ese nombre está reservado." });

        await using var unitOfWork = _formUnitOfWorkFactory.Create();
        var available = !await unitOfWork.UsuarioRepository.NameExistsAsync(candidate, excludingId);
        return Json(new
        {
            available,
            message = available ? "Nombre disponible." : "Ese nombre ya está en uso."
        });
    }
}

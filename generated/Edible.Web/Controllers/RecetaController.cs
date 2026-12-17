// HARIA-WEB MVC managed controller
/*PROTECTED REGION ID(RecetaController_usings) START*/
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Edible.Domain.Entities;
using Edible.Application.Services;
using Edible.Web.Assemblers;

using Edible.Domain.Enums;
using Edible.Web.Utils.Files;
/*PROTECTED REGION END*/

namespace Edible.Web.Controllers;

/*PROTECTED REGION ID(RecetaController_class_attributes) ENABLED START*/
[Authorize]
/*PROTECTED REGION END*/
public partial class RecetaController : Controller
{
    /*PROTECTED REGION ID(RecetaController_dependencies) START*/
    private readonly Edible.Application.Abstractions.IUnitOfWorkFactory _useCaseUnitOfWorkFactory;
    private readonly RecetaService _recetaService;
    private readonly ILogger<RecetaController> _logger;
    private readonly Edible.Application.Abstractions.IUnitOfWorkFactory _formUnitOfWorkFactory;
    private readonly IWebFileStorage _files;
    public RecetaController(RecetaService recetaService, Edible.Application.Abstractions.IUnitOfWorkFactory formUnitOfWorkFactory, Edible.Application.Abstractions.IUnitOfWorkFactory useCaseUnitOfWorkFactory, IWebFileStorage files, ILogger<RecetaController>? logger = null)
    {
        _recetaService = recetaService;

        _formUnitOfWorkFactory = formUnitOfWorkFactory;
        _useCaseUnitOfWorkFactory = useCaseUnitOfWorkFactory;
        _files = files;
        _logger = logger ?? global::Microsoft.Extensions.Logging.Abstractions.NullLogger<RecetaController>.Instance;
    }
    /*PROTECTED REGION END*/
    [HttpGet]
    /*PROTECTED REGION ID(RecetaController_Index_GET_attributes) ENABLED START*/
    [Authorize(Roles = "Administrador")]
    /*PROTECTED REGION END*/
    public async Task<IActionResult> Index()
    {
    /*PROTECTED REGION ID(RecetaController_Index_GET_body) START*/

        var entities = await _recetaService.ReadAllAsync();
        return View(entities.Select(RecetaAssembler.ToViewModel).ToList());
    /*PROTECTED REGION END*/
    }

    [HttpGet]
    /*PROTECTED REGION ID(RecetaController_Details_GET_attributes) START*/
    /*PROTECTED REGION END*/
    public async Task<IActionResult> Details(int id)
    {
    /*PROTECTED REGION ID(RecetaController_Details_GET_body) ENABLED START*/
        var entity = await _recetaService.ReadOIDAsync(id);
        if (entity is null) return NotFound();
        ViewData["UsuarioOptions"] = await RecetaWebSupport.LoadUsuarioOptionsAsync(_formUnitOfWorkFactory, User, entity.Chef?.Id);
        ViewData["Nutricion"] = RecetaWebSupport.CalcularNutricion(entity);
        ViewData["PuedeGestionar"] = RecetaWebSupport.CanManageReceta(User, entity.Chef?.Id);

        await using var unitOfWork = _formUnitOfWorkFactory.Create();
        if (RecetaWebSupport.CurrentUserId(User) is not int usuarioId) return Challenge();
        ViewData["Guardada"] = await unitOfWork.RecetaRepository.EstaGuardadaAsync(id, usuarioId);
        var comentarios = await unitOfWork.ComentarioRepository.ReadAllAsync();
        ViewData["Comentarios"] = comentarios
            .Where(comentario => comentario.Receta is not null && comentario.Receta.Id == id)
            .OrderByDescending(comentario => comentario.Id)
            .Select(comentario =>
            {
                var viewModel = ComentarioAssembler.ToViewModel(comentario);
                viewModel.MeGustaCount = comentario.UsuariosQueLesGusta.Count;
                viewModel.LeGusta = comentario.UsuariosQueLesGusta.Any(usuario => usuario.Id == usuarioId);
                return viewModel;
            })
            .ToList();
        return View(RecetaAssembler.ToViewModel(entity));
    /*PROTECTED REGION END*/
    }

    [HttpGet]
    /*PROTECTED REGION ID(RecetaController_Create_GET_attributes) ENABLED START*/
    [Authorize(Roles = "Chef,Administrador")]
    /*PROTECTED REGION END*/
    public async Task<IActionResult> Create()
    {
    /*PROTECTED REGION ID(RecetaController_Create_GET_body) START*/

        var model = new Edible.Web.ViewModels.RecetaViewModel();
        model.Lineas.Add(new());
        if (!RecetaWebSupport.IsAdmin(User))
        {
            model.ChefId = RecetaWebSupport.CurrentUserId(User);
            if (model.ChefId is null) return Forbid();
        }
        model.ValoracionMedia = 0;
        await LoadFormOptionsAsync(model);
        return View(model);
    /*PROTECTED REGION END*/
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    /*PROTECTED REGION ID(RecetaController_Create_POST_attributes) ENABLED START*/
    [Authorize(Roles = "Chef,Administrador")]
    /*PROTECTED REGION END*/
    public async Task<IActionResult> Create(Edible.Web.ViewModels.RecetaViewModel model)
    {
    /*PROTECTED REGION ID(RecetaController_Create_POST_body) ENABLED START*/


        await using var unitOfWork = _formUnitOfWorkFactory.Create();
        var service = new global::Edible.Application.Services.RecetaService(unitOfWork);

        if (!RecetaWebSupport.IsAdmin(User))
        {
            model.ChefId = RecetaWebSupport.CurrentUserId(User);
            if (model.ChefId is null) return Forbid();
        }

        model.Pasos ??= new();
        model.Lineas ??= new();
        if (model.Pasos.Count > 500) return BadRequest("Número de líneas no válido (máximo 500).");
        if (model.Lineas.Count > 500) return BadRequest("Número de líneas no válido (máximo 500).");
        if (model.Pasos.Count == 0) ModelState.AddModelError(nameof(model.Pasos), "Añade al menos un paso.");
        await LoadFormOptionsAsync(model, unitOfWork);
        if (model.ChefId is int selectedChef &&
            !model.ChefOptions.Any(option => option.Value == Convert.ToString(selectedChef, System.Globalization.CultureInfo.InvariantCulture)))
            ModelState.AddModelError("ChefId", "Selecciona un registro existente de Chef.");
        if (model.ChefId is null) ModelState.AddModelError("ChefId", "Debes seleccionar una opción.");

        if (model.Pasos is null) { model.Pasos = new(); ModelState.AddModelError(nameof(model.Pasos), "Debes indicar las líneas."); }
        if (model.Pasos.Count < 0 || model.Pasos.Count > 500)
            ModelState.AddModelError(nameof(model.Pasos), "Número de líneas no válido (máximo 500).");

        for (var index = 0; index < model.Pasos.Count; index++)
        {
            var row = model.Pasos[index];
            if (!EqualityComparer<int>.Default.Equals(row.Id, default!))
                ModelState.AddModelError($"Pasos[{index}].Id", "La línea no pertenece a este registro o está repetida.");
        }
        if (model.Lineas is null) { model.Lineas = new(); ModelState.AddModelError(nameof(model.Lineas), "Debes indicar las líneas."); }
        if (model.Lineas.Count < 1 || model.Lineas.Count > 500)
            ModelState.AddModelError(nameof(model.Lineas), "Número de líneas no válido (máximo 500).");

        for (var index = 0; index < model.Lineas.Count; index++)
        {
            var row = model.Lineas[index];
            if (!EqualityComparer<int>.Default.Equals(row.Id, default!))
                ModelState.AddModelError($"Lineas[{index}].Id", "La línea no pertenece a este registro o está repetida.");
            if (row.IngredienteCatalogoId is int selectedRowLineasIngredienteCatalogo &&
                !row.IngredienteCatalogoOptions.Any(option => option.Value == Convert.ToString(selectedRowLineasIngredienteCatalogo, System.Globalization.CultureInfo.InvariantCulture)))
                ModelState.AddModelError($"Lineas[{index}].IngredienteCatalogoId", "Selecciona un registro existente de Ingrediente.");
            if (row.IngredienteCatalogoId is null) ModelState.AddModelError($"Lineas[{index}].IngredienteCatalogoId", "Debes seleccionar una opción.");
        }
        ValidateCanonicalIngredientUnits(model);

        await ValidateRecipeUploadsAsync(model);

        if (!ModelState.IsValid) return View(model);


        var savedUploads = new List<string>();
        int createdId;
        try
        {
            await unitOfWork.BeginTransactionAsync("MVC.Receta.Create");
            var submittedPasos = await service.PrepareRecetaPasosAsync(null,
                model.Pasos.Select(row => (row.Id, PasoAssembler.Create(row))).ToList());
            var submittedLineas = await service.PrepareRecetaLineasAsync(null,
                model.Lineas.Select(row => (row.Id, LineaRecetaAssembler.Create(row), row.IngredienteCatalogoId)).ToList());
            for (var index = 0; index < submittedPasos.Count; index++)
                submittedPasos[index].Orden = index + 1;
            for (var index = 0; index < submittedLineas.Count; index++)
                submittedLineas[index].UnidadMedida = model.Lineas[index].UnidadMedida;

            var entity = await service.NewAsync(model.Nombre, model.Descripcion, model.DietaEspecial, model.ValoracionMedia, model.TiempoRealizacion, model.Dificultad, model.ChefId.GetValueOrDefault(), submittedLineas);
            createdId = entity.Id;
            entity.Raciones = model.Raciones;

            await service.ApplyRecetaRelationsAsync(entity, p_chef_id: model.ChefId, p_pasos: submittedPasos, p_lineas: submittedLineas);

            entity.Foto1 = await SaveRecipeImageAsync(model.Foto1Upload, entity.Id, "Foto1", savedUploads);
            entity.Foto2 = await SaveRecipeImageAsync(model.Foto2Upload, entity.Id, "Foto2", savedUploads);
            entity.Foto3 = await SaveRecipeImageAsync(model.Foto3Upload, entity.Id, "Foto3", savedUploads);

            for (var index = 0; index < submittedPasos.Count; index++)
            {
                var image = await SaveStepImageAsync(model.Pasos[index].ImagenUpload, entity.Id, index + 1, savedUploads);
                submittedPasos[index].Imagen = image;
            }

            await service.ModifierRecetaDefaultAsync(entity);


            await unitOfWork.CommitAsync();
        }
        catch (Exception error)
        {
            await unitOfWork.RollbackAsync();
            foreach (var upload in savedUploads)
                await _files.DeleteNewAsync(upload);
            if (error is OperationCanceledException) throw;
            _logger.LogError(error, "Could not save the record and its lines.");
            ModelState.AddModelError(string.Empty, "No se han podido guardar el registro y sus líneas.");
            return View(model);
        }

        TempData["Success"] = "Receta publicada.";
        return RedirectToAction(nameof(Details), new { id = createdId });
    /*PROTECTED REGION END*/
    }

    [HttpGet]
    /*PROTECTED REGION ID(RecetaController_Edit_GET_attributes) ENABLED START*/
    [Authorize(Roles = "Chef,Administrador")]
    /*PROTECTED REGION END*/
    public async Task<IActionResult> Edit(int id)
    {
    /*PROTECTED REGION ID(RecetaController_Edit_GET_body) START*/

        var entity = await _recetaService.ReadOIDAsync(id);
        if (entity is null) return NotFound();
        if (!RecetaWebSupport.CanManageReceta(User, entity.Chef?.Id)) return Forbid();
        var model = RecetaAssembler.ToViewModel(entity);
        await LoadFormOptionsAsync(model);
        return View(model);
    /*PROTECTED REGION END*/
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    /*PROTECTED REGION ID(RecetaController_Edit_POST_attributes) ENABLED START*/
    [Authorize(Roles = "Chef,Administrador")]
    /*PROTECTED REGION END*/
    public async Task<IActionResult> Edit(int id, Edible.Web.ViewModels.RecetaViewModel model)
    {
    /*PROTECTED REGION ID(RecetaController_Edit_POST_body) ENABLED START*/


        await using var unitOfWork = _formUnitOfWorkFactory.Create();
        var service = new global::Edible.Application.Services.RecetaService(unitOfWork);

        var entity = await service.ReadOIDRecetaDefaultAsync(id);
        if (entity is null) return NotFound();
        if (!RecetaWebSupport.CanManageReceta(User, entity.Chef?.Id)) return Forbid();
        model.Id = id;
        model.ValoracionMedia = entity.ValoracionMedia;
        if (!RecetaWebSupport.IsAdmin(User))
        {
            model.ChefId = entity.Chef?.Id;
        }

        model.Pasos ??= new();
        model.Lineas ??= new();
        if (model.Pasos.Count > 500) return BadRequest("Número de líneas no válido (máximo 500).");
        if (model.Lineas.Count > 500) return BadRequest("Número de líneas no válido (máximo 500).");
        if (model.Pasos.Count == 0) ModelState.AddModelError(nameof(model.Pasos), "Añade al menos un paso.");
        await LoadFormOptionsAsync(model, unitOfWork);
        if (model.ChefId is int selectedChef &&
            !model.ChefOptions.Any(option => option.Value == Convert.ToString(selectedChef, System.Globalization.CultureInfo.InvariantCulture)))
            ModelState.AddModelError("ChefId", "Selecciona un registro existente de Chef.");
        if (model.ChefId is null) ModelState.AddModelError("ChefId", "Debes seleccionar una opción.");

        if (model.Pasos is null) { model.Pasos = new(); ModelState.AddModelError(nameof(model.Pasos), "Debes indicar las líneas."); }
        if (model.Pasos.Count < 0 || model.Pasos.Count > 500)
            ModelState.AddModelError(nameof(model.Pasos), "Número de líneas no válido (máximo 500).");
        var seenPasos = new HashSet<int>();
        for (var index = 0; index < model.Pasos.Count; index++)
        {
            var row = model.Pasos[index];
            if (!EqualityComparer<int>.Default.Equals(row.Id, default!) &&
                (!entity.Pasos.Any(child => child.Id.Equals(row.Id)) || !seenPasos.Add(row.Id)))
                ModelState.AddModelError($"Pasos[{index}].Id", "La línea no pertenece a este registro o está repetida.");

        }
        if (model.Lineas is null) { model.Lineas = new(); ModelState.AddModelError(nameof(model.Lineas), "Debes indicar las líneas."); }
        if (model.Lineas.Count < 1 || model.Lineas.Count > 500)
            ModelState.AddModelError(nameof(model.Lineas), "Número de líneas no válido (máximo 500).");
        var seenLineas = new HashSet<int>();
        for (var index = 0; index < model.Lineas.Count; index++)
        {
            var row = model.Lineas[index];
            if (!EqualityComparer<int>.Default.Equals(row.Id, default!) &&
                (!entity.Lineas.Any(child => child.Id.Equals(row.Id)) || !seenLineas.Add(row.Id)))
                ModelState.AddModelError($"Lineas[{index}].Id", "La línea no pertenece a este registro o está repetida.");
        if (row.IngredienteCatalogoId is int selectedRowLineasIngredienteCatalogo &&
            !row.IngredienteCatalogoOptions.Any(option => option.Value == Convert.ToString(selectedRowLineasIngredienteCatalogo, System.Globalization.CultureInfo.InvariantCulture)))
            ModelState.AddModelError($"Lineas[{index}].IngredienteCatalogoId", "Selecciona un registro existente de Ingrediente.");
        if (row.IngredienteCatalogoId is null) ModelState.AddModelError($"Lineas[{index}].IngredienteCatalogoId", "Debes seleccionar una opción.");
        }
        ValidateCanonicalIngredientUnits(model);

        await ValidateRecipeUploadsAsync(model);
        model.Foto1 = entity.Foto1;
        model.Foto2 = entity.Foto2;
        model.Foto3 = entity.Foto3;
        foreach (var row in model.Pasos)
            row.Imagen = entity.Pasos.FirstOrDefault(child => child.Id == row.Id)?.Imagen;
        if (!ModelState.IsValid) return View(model);

        var oldImagePaths = new List<string?> { entity.Foto1, entity.Foto2, entity.Foto3 };
        oldImagePaths.AddRange(entity.Pasos.Select(paso => paso.Imagen));
        var savedUploads = new List<string>();
        try
        {
            await unitOfWork.BeginTransactionAsync("MVC.Receta.Edit");
            var submittedPasos = await service.PrepareRecetaPasosAsync(entity,
                model.Pasos.Select(row => (row.Id, PasoAssembler.Create(row))).ToList());
            var submittedLineas = await service.PrepareRecetaLineasAsync(entity,
                model.Lineas.Select(row => (row.Id, LineaRecetaAssembler.Create(row), row.IngredienteCatalogoId)).ToList());

            await service.ModifyAsync(id, model.Nombre, model.Descripcion, model.DietaEspecial, model.ValoracionMedia, model.TiempoRealizacion, model.Dificultad, model.ChefId.GetValueOrDefault());
            entity = await service.ReadOIDRecetaDefaultAsync(id) ?? throw new InvalidOperationException("Entity disappeared during update.");
            entity.Raciones = model.Raciones;
            await service.ApplyRecetaRelationsAsync(entity, p_chef_id: model.ChefId, p_pasos: submittedPasos, p_lineas: submittedLineas);

            entity.Foto1 = await SaveRecipeImageAsync(model.Foto1Upload, id, "Foto1", savedUploads)
                ?? (model.EliminarFoto1 ? null : entity.Foto1);
            entity.Foto2 = await SaveRecipeImageAsync(model.Foto2Upload, id, "Foto2", savedUploads)
                ?? (model.EliminarFoto2 ? null : entity.Foto2);
            entity.Foto3 = await SaveRecipeImageAsync(model.Foto3Upload, id, "Foto3", savedUploads)
                ?? (model.EliminarFoto3 ? null : entity.Foto3);

            for (var index = 0; index < submittedPasos.Count; index++)
            {
                var image = await SaveStepImageAsync(model.Pasos[index].ImagenUpload, id, index + 1, savedUploads);
                if (image is not null)
                    submittedPasos[index].Imagen = image;
                else if (model.Pasos[index].EliminarImagen)
                    submittedPasos[index].Imagen = null;
            }

            await service.ModifierRecetaDefaultAsync(entity);


            await unitOfWork.CommitAsync();
        }
        catch (Exception error)
        {
            await unitOfWork.RollbackAsync();
            foreach (var upload in savedUploads)
                await _files.DeleteNewAsync(upload);
            if (error is OperationCanceledException) throw;
            _logger.LogError(error, "Could not save the record and its lines.");
            ModelState.AddModelError(string.Empty, "No se han podido guardar el registro y sus líneas.");
            return View(model);
        }

        var retainedImagePaths = new HashSet<string>(
            new[] { entity.Foto1, entity.Foto2, entity.Foto3 }
                .Concat(entity.Pasos.Select(paso => paso.Imagen))
                .Where(path => !string.IsNullOrWhiteSpace(path))
                .Select(path => path!),
            StringComparer.Ordinal);
        foreach (var oldPath in oldImagePaths
                     .Where(path => !string.IsNullOrWhiteSpace(path))
                     .Select(path => path!)
                     .Distinct(StringComparer.Ordinal)
                     .Where(path => !retainedImagePaths.Contains(path)))
        {
            await _files.DeleteReplacedAsync(oldPath);
        }

        TempData["Success"] = "Receta actualizada.";
        return RedirectToAction(nameof(Details), new { id });
    /*PROTECTED REGION END*/
    }

    [HttpGet]
    /*PROTECTED REGION ID(RecetaController_Delete_GET_attributes) ENABLED START*/
    [Authorize(Roles = "Chef,Administrador")]
    /*PROTECTED REGION END*/
    public async Task<IActionResult> Delete(int id)
    {
    /*PROTECTED REGION ID(RecetaController_Delete_GET_body) START*/

        var entity = await _recetaService.ReadOIDAsync(id);
        if (entity is null) return NotFound();
        if (!RecetaWebSupport.CanManageReceta(User, entity.Chef?.Id)) return Forbid();
        return View(RecetaAssembler.ToViewModel(entity));
    /*PROTECTED REGION END*/
    }

    [HttpPost]
    [ActionName("Delete")]
    [ValidateAntiForgeryToken]
    /*PROTECTED REGION ID(RecetaController_DeleteConfirmed_POST_attributes) ENABLED START*/
    [Authorize(Roles = "Chef,Administrador")]
    /*PROTECTED REGION END*/
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
    /*PROTECTED REGION ID(RecetaController_DeleteConfirmed_POST_body) ENABLED START*/

        var entity = await _recetaService.ReadOIDAsync(id);
        if (entity is null) return NotFound();
        if (!RecetaWebSupport.CanManageReceta(User, entity.Chef?.Id)) return Forbid();
        if (!ModelState.IsValid) return View("Delete", RecetaAssembler.ToViewModel(entity));

        var imagePaths = new[] { entity.Foto1, entity.Foto2, entity.Foto3 }
            .Concat(entity.Pasos.Select(paso => paso.Imagen))
            .Where(path => !string.IsNullOrWhiteSpace(path))
            .Select(path => path!)
            .Distinct(StringComparer.Ordinal)
            .ToList();

        try
        {
            await _recetaService.DestroyAsync(id);
        }
        catch (Exception error) when (error is not OperationCanceledException)
        {
            _logger.LogError(error, "Could not delete Receta {Id}.", id);
            TempData["Error"] = "No se ha podido eliminar la receta porque tiene datos relacionados.";
            return RedirectToAction(nameof(Details), new { id });
        }

        foreach (var imagePath in imagePaths)
        {
            await _files.DeleteEntityFileAsync(imagePath);
        }

        TempData["Success"] = "Receta eliminada.";
        return RecetaWebSupport.IsAdmin(User)
            ? RedirectToAction(nameof(Index))
            : RedirectToAction(nameof(MisRecetas));
    /*PROTECTED REGION END*/
    }

    [HttpGet]
    /*PROTECTED REGION ID(RecetaController_BusquedaAvanzada_GET_attributes) START*/
    /*PROTECTED REGION END*/
    public async Task<IActionResult> BusquedaAvanzada(DietaEspecial p_dieta, float p_notaMinima, int p_tiempoMin, int p_tiempoMax, int p_dificultad, Alergenos p_alergenoExcluido, int p_ingrediente_oid, string? p_nombre, int[]? p_ingredientes, Alergenos[]? p_alergenos, bool p_soloNevera, bool p_mostrarTodas = false, bool p_soloCocinables = false)
    {
    /*PROTECTED REGION ID(RecetaController_BusquedaAvanzada_GET_body) ENABLED START*/

        var model = await BuildBusquedaAvanzadaAsync(p_dieta, p_notaMinima, p_tiempoMin, p_tiempoMax, p_dificultad, p_alergenoExcluido, p_ingrediente_oid, p_nombre, p_ingredientes, p_alergenos, p_soloNevera, p_mostrarTodas, p_soloCocinables);
        return View(model);
    /*PROTECTED REGION END*/
    }

    [HttpGet]
    /*PROTECTED REGION ID(RecetaController_BuscarNombre_GET_attributes) START*/
    /*PROTECTED REGION END*/
    public async Task<IActionResult> BuscarNombre(string p_nombre)
    {
    /*PROTECTED REGION ID(RecetaController_BuscarNombre_GET_body) ENABLED START*/

        // Vista HTML con formulario GET; sin p_nombre solo se muestra el formulario.
        var buscado = p_nombre is not null;
        var recetas = new List<Edible.Web.ViewModels.RecetaViewModel>();
        if (buscado)
        {
            var result = await _recetaService.BuscarNombreAsync(p_nombre!);
            recetas = result.Select(RecetaAssembler.ToViewModel).ToList();
        }
        ViewData["p_nombre"] = p_nombre ?? string.Empty;
        ViewData["Buscado"] = buscado;
        return View(recetas);
    /*PROTECTED REGION END*/
    }

    [HttpGet]
    /*PROTECTED REGION ID(RecetaController_RecetasPorNevera_GET_attributes) START*/
    /*PROTECTED REGION END*/
    public async Task<IActionResult> RecetasPorNevera(int p_nevera_oid)
    {
    /*PROTECTED REGION ID(RecetaController_RecetasPorNevera_GET_body) ENABLED START*/

        // Solo se ofrecen las neveras que el usuario puede consultar (la suya; todas si es administrador).
        var neveras = await RecetaWebSupport.LoadNeveraOptionsAsync(_formUnitOfWorkFactory, User);
        var seleccionada = p_nevera_oid > 0;
        var recetas = new List<Edible.Web.ViewModels.RecetaViewModel>();
        if (seleccionada)
        {
            var idTexto = p_nevera_oid.ToString(System.Globalization.CultureInfo.InvariantCulture);
            if (!neveras.Any(option => option.Value == idTexto)) return Forbid();
            var result = await _recetaService.RecetasPorNeveraAsync(p_nevera_oid);
            recetas = result.Select(RecetaAssembler.ToViewModel).ToList();
        }
        ViewData["NeveraOptions"] = neveras;
        ViewData["p_nevera_oid"] = p_nevera_oid;
        ViewData["Buscado"] = seleccionada;
        return View(recetas);
    /*PROTECTED REGION END*/
    }

    /*PROTECTED REGION ID(RecetaController_method_LoadFormOptionsAsync_EdibleWebViewModelsRecetaViewModel) START*/
    private async Task LoadFormOptionsAsync(Edible.Web.ViewModels.RecetaViewModel model)
    {
        await using var unitOfWork = _formUnitOfWorkFactory.Create();
        await LoadFormOptionsAsync(model, unitOfWork);
    }
    /*PROTECTED REGION END*/

    /*PROTECTED REGION ID(RecetaController_method_LoadFormOptionsAsync_EdibleWebViewModelsRecetaViewModel_EdibleApplicationAbstractionsIUnitOfWork) START*/
    private async Task LoadFormOptionsAsync(Edible.Web.ViewModels.RecetaViewModel model, Edible.Application.Abstractions.IUnitOfWork unitOfWork)
    {
        if (model.Pasos.Count > 500) { ModelState.AddModelError(nameof(model.Pasos), "Máximo 500 líneas."); return; }
        if (model.Lineas.Count > 500) { ModelState.AddModelError(nameof(model.Lineas), "Máximo 500 líneas."); return; }
        var options0 = (await unitOfWork.ChefRepository.ReadAllAsync()).Select(item => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem { Value = Convert.ToString(item.Id, System.Globalization.CultureInfo.InvariantCulture), Text = Convert.ToString(item.Name, System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty }).ToList();
        var ingredientes = (await unitOfWork.IngredienteRepository.ReadAllAsync()).ToList();
        var options1 = ingredientes.Select(item => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem { Value = Convert.ToString(item.Id, System.Globalization.CultureInfo.InvariantCulture), Text = Convert.ToString(item.Nombre, System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty }).ToList();
        model.ChefOptions = options0.Select(item => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem
        {
            Value = item.Value,
            Text = item.Text
        }).ToList();
        model.IngredienteOptions = options1.Select(item => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem
        {
            Value = item.Value,
            Text = item.Text
        }).ToList();
        model.IngredienteUnidades = ingredientes.ToDictionary(item => item.Id, item => item.UnidadMedida);
        foreach (var row in model.Pasos)
        {

        }

        foreach (var row in model.Lineas)
        {
        row.IngredienteCatalogoOptions = options1.Select(item => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem
        {
            Value = item.Value,
            Text = item.Text
        }).ToList();
        }
        model.LineasTemplate.IngredienteCatalogoOptions = options1.Select(item => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem
        {
            Value = item.Value,
            Text = item.Text
        }).ToList();
    }
    /*PROTECTED REGION END*/

    private void ValidateCanonicalIngredientUnits(Edible.Web.ViewModels.RecetaViewModel model)
    {
        for (var index = 0; index < model.Lineas.Count; index++)
        {
            var line = model.Lineas[index];
            if (line.IngredienteCatalogoId is int ingredientId &&
                model.IngredienteUnidades.TryGetValue(ingredientId, out var canonicalUnit) &&
                !string.Equals(line.UnidadMedida, canonicalUnit, StringComparison.Ordinal))
            {
                ModelState.AddModelError(
                    $"Lineas[{index}].UnidadMedida",
                    $"Este ingrediente se mide en {canonicalUnit}.");
            }
        }
    }

}
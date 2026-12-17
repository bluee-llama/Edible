// Parcial manual independiente: la lógica de presentación de Receta.busquedaAvanzada vive aquí
// para no mezclarla con RecetaController.Manual.cs (Compartir, ComprobarIngredientesDisponibles...).
// La acción GET (RecetaController.BusquedaAvanzada) está en RecetaController.cs, en su región ENABLED,
// y delega en BuildBusquedaAvanzadaAsync.
using Microsoft.AspNetCore.Mvc;
using Edible.Domain.Enums;
using Edible.Web.Assemblers;
using Edible.Web.ViewModels;

namespace Edible.Web.Controllers;

public partial class RecetaController
{
    private async Task<BusquedaAvanzadaViewModel> BuildBusquedaAvanzadaAsync(
        DietaEspecial p_dieta, float p_notaMinima, int p_tiempoMin, int p_tiempoMax,
        int p_dificultad, Alergenos p_alergenoExcluido, int p_ingrediente_oid,
        string? p_nombre, int[]? p_ingredientes, Alergenos[]? p_alergenos, bool p_soloNevera,
        bool p_mostrarTodas, bool p_soloCocinables)
    {
        var ingredientesSeleccionados = (p_ingredientes ?? Array.Empty<int>())
            .Concat(p_ingrediente_oid > 0 ? new[] { p_ingrediente_oid } : Array.Empty<int>())
            .Where(id => id > 0)
            .Distinct()
            .ToList();
        var alergenosSeleccionados = (p_alergenos ?? Array.Empty<Alergenos>())
            .Where(alergeno => Enum.IsDefined(typeof(Alergenos), alergeno) && alergeno != Alergenos.ninguno)
            .Distinct()
            .ToList();

        var model = new BusquedaAvanzadaViewModel
        {
            Dieta = p_dieta,
            NotaMinima = p_notaMinima,
            TiempoMin = p_tiempoMin,
            TiempoMax = p_tiempoMax,
            Dificultad = p_dificultad,
            AlergenoExcluido = p_alergenoExcluido,
            IngredienteId = p_ingrediente_oid,
            Nombre = p_nombre?.Trim() ?? string.Empty,
            IngredientesSeleccionados = ingredientesSeleccionados,
            AlergenosSeleccionados = alergenosSeleccionados,
            SoloNevera = p_soloNevera || p_soloCocinables,
            SoloCocinables = p_soloCocinables,
            MostrarTodas = p_mostrarTodas,
            // Solo se ejecuta la búsqueda cuando llegan parámetros en la URL (formulario enviado).
            Buscado = p_mostrarTodas || Request.Query.Count > 0
        };

        await using (var unitOfWork = _formUnitOfWorkFactory.Create())
        {
            model.IngredienteOptions = (await unitOfWork.IngredienteRepository.ReadAllAsync())
                .OrderBy(i => i.Nombre)
                .Select(i => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem
                {
                    Value = Convert.ToString(i.Id, System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty,
                    Text = i.Nombre
                }).ToList();
        }

        if (ingredientesSeleccionados.Any(id => !model.IngredienteOptions.Any(option => option.Value == id.ToString(System.Globalization.CultureInfo.InvariantCulture))))
            ModelState.AddModelError(nameof(model.IngredientesSeleccionados), "Selecciona ingredientes válidos.");

        var neveraId = await RecetaWebSupport.FindMiNeveraIdAsync(_formUnitOfWorkFactory, User);
        if (neveraId is int idNevera)
        {
            await using var unitOfWork = _formUnitOfWorkFactory.Create();
            model.ExistenciasNevera = (await unitOfWork.IngredienteNeveraRepository.ReadAllAsync())
                .Where(item => item.Nevera.Id == idNevera && item.Cantidad > 0)
                .GroupBy(item => item.IngredienteCatalogo.Id)
                .ToDictionary(group => group.Key, group => group.Sum(item => item.Cantidad));
        }

        var recetas = await _recetaService.ReadAllAsync();
        model.TiempoMaximoDisponible = recetas.Count == 0 ? 0 : recetas.Max(receta => receta.TiempoRealizacion);
        var idsCocinables = p_soloCocinables && neveraId is int neveraParaCocinar
            ? (await _recetaService.RecetasPorNeveraAsync(neveraParaCocinar)).Select(receta => receta.Id).ToHashSet()
            : new HashSet<int>();

        if (model.Buscado)
        {
            if (p_tiempoMax > 0 && p_tiempoMin > p_tiempoMax)
                ModelState.AddModelError(nameof(model.TiempoMin), "El tiempo mínimo no puede ser mayor que el máximo.");
            else if (ModelState.IsValid)
            {
                model.Resultados = recetas
                    .Where(receta => string.IsNullOrWhiteSpace(model.Nombre) ||
                        receta.Nombre.Contains(model.Nombre, StringComparison.OrdinalIgnoreCase))
                    .Where(receta => p_dieta == DietaEspecial.ninguna ||
                        UsuarioWebSupport.DietaCompatible(receta.DietaEspecial, p_dieta))
                    .Where(receta => !p_soloCocinables || idsCocinables.Contains(receta.Id))
                    .Where(receta => receta.ValoracionMedia >= p_notaMinima)
                    .Where(receta => receta.TiempoRealizacion >= p_tiempoMin &&
                        (p_tiempoMax <= 0 || receta.TiempoRealizacion <= p_tiempoMax))
                    .Where(receta => p_dificultad <= 0 || receta.Dificultad <= p_dificultad)
                    .Where(receta => ingredientesSeleccionados.All(id =>
                        receta.Lineas.Any(linea => linea.IngredienteCatalogo?.Id == id)))
                    .Where(receta => (p_alergenoExcluido == Alergenos.ninguno ||
                        !receta.Lineas.Any(linea => linea.IngredienteCatalogo?.Alergenos.Contains(p_alergenoExcluido) == true)) &&
                        !receta.Lineas.Any(linea => linea.IngredienteCatalogo is not null &&
                            linea.IngredienteCatalogo.Alergenos.Any(alergeno => alergenosSeleccionados.Contains(alergeno))))
                    .Where(receta => !p_soloNevera || (receta.Lineas.Count > 0 &&
                        receta.Lineas.Any(linea => linea.IngredienteCatalogo is not null &&
                            model.ExistenciasNevera.ContainsKey(linea.IngredienteCatalogo.Id))))
                    .OrderByDescending(receta => !p_soloCocinables && p_soloNevera &&
                        receta.Lineas.Any(linea => linea.IngredienteCatalogo is not null) &&
                        receta.Lineas.Where(linea => linea.IngredienteCatalogo is not null)
                            .All(linea => model.ExistenciasNevera.ContainsKey(linea.IngredienteCatalogo!.Id)))
                    .ThenByDescending(receta => !p_soloCocinables && p_soloNevera
                        ? receta.Lineas.Count(linea => linea.IngredienteCatalogo is not null &&
                            model.ExistenciasNevera.ContainsKey(linea.IngredienteCatalogo.Id))
                        : 0)
                    .ThenByDescending(receta => p_soloCocinables || p_dieta != DietaEspecial.ninguna
                        ? receta.ValoracionMedia
                        : 0)
                    .ThenBy(receta => receta.Nombre)
                    .Select(RecetaAssembler.ToViewModel)
                    .ToList();
            }
        }
        return model;
    }
}

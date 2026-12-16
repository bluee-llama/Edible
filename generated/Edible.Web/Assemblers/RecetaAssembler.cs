// HARIA-WEB MVC managed assembler
using Edible.Domain.Entities;

namespace Edible.Web.Assemblers;

public static class RecetaAssembler
{
    /*PROTECTED REGION ID(RecetaAssembler_method_ToViewModel) START*/
    public static Edible.Web.ViewModels.RecetaViewModel ToViewModel(Receta entity) =>
        new()
        {
            Id = entity.Id,
            Nombre = entity.Nombre,
            Descripcion = entity.Descripcion,
            DietaEspecial = entity.DietaEspecial,
            ValoracionMedia = entity.ValoracionMedia,
            TiempoRealizacion = entity.TiempoRealizacion,
            Dificultad = entity.Dificultad,
            Raciones = entity.Raciones,
            Foto1 = entity.Foto1,
            Foto2 = entity.Foto2,
            Foto3 = entity.Foto3,
            ChefId = entity.Chef?.Id,
            ChefLabel = entity.Chef is null ? null : Convert.ToString(entity.Chef.Name, System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty,
            ChefFotoPerfil = entity.Chef?.FotoPerfil,
            Pasos = entity.Pasos.OrderBy(paso => paso.Orden).ThenBy(paso => paso.Id).Select(PasoAssembler.ToViewModel).ToList(),
            Lineas = entity.Lineas.Select(LineaRecetaAssembler.ToViewModel).ToList(),
        };
    /*PROTECTED REGION END*/

    /*PROTECTED REGION ID(RecetaAssembler_method_ApplyToEntity) START*/
    public static void ApplyToEntity(Edible.Web.ViewModels.RecetaViewModel model, Receta entity)
    {
        // Use validated input and a server-loaded entity. Persist through Application.
        // Identifiers, secrets and stored file paths are never copied from the client.
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(entity);
        entity.Nombre = model.Nombre;
        entity.Descripcion = model.Descripcion;
        entity.DietaEspecial = model.DietaEspecial;
        entity.ValoracionMedia = model.ValoracionMedia;
        entity.TiempoRealizacion = model.TiempoRealizacion;
        entity.Dificultad = model.Dificultad;
        entity.Raciones = model.Raciones;
    }
    /*PROTECTED REGION END*/

    /*PROTECTED REGION ID(RecetaAssembler_custom) ENABLED START*/
    // Add custom properties, validation helpers or actions here.
    /*PROTECTED REGION END*/
}

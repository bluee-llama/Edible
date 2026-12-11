// HARIA-WEB MVC managed assembler
using Edible.Domain.Entities;

namespace Edible.Web.Assemblers;

public static class UsuarioAssembler
{
    /*PROTECTED REGION ID(UsuarioAssembler_method_ToViewModel) START*/
    public static Edible.Web.ViewModels.UsuarioViewModel ToViewModel(Usuario entity) =>
        new()
        {
            Id = entity.Id,
            Name = entity.Name,
            Email = entity.Email ?? string.Empty,
            Publico = entity.Publico,
            EsChef = entity is Chef,
            Dieta = entity.Dieta,
            NeveraId = entity.Nevera?.Id,
            NeveraLabel = entity.Nevera is null ? null : Convert.ToString(entity.Nevera.Id, System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty,
            ListaCompraId = entity.ListaCompra?.Id,
            ListaCompraLabel = entity.ListaCompra is null ? null : Convert.ToString(entity.ListaCompra.Id, System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty,
        };
    /*PROTECTED REGION END*/

    /*PROTECTED REGION ID(UsuarioAssembler_method_ApplyToEntity) START*/
    public static void ApplyToEntity(Edible.Web.ViewModels.UsuarioViewModel model, Usuario entity)
    {
        // Use validated input and a server-loaded entity. Persist through Application.
        // Identifiers, secrets and stored file paths are never copied from the client.
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(entity);
        entity.Name = model.Name;
        entity.Email = model.Email.Trim();
        entity.Publico = model.Publico;
        entity.Dieta = model.Dieta;
    }
    /*PROTECTED REGION END*/

    /*PROTECTED REGION ID(UsuarioAssembler_custom) ENABLED START*/
    // Add custom properties, validation helpers or actions here.
    /*PROTECTED REGION END*/
}

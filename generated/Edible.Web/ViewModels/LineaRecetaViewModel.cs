using System.ComponentModel.DataAnnotations;

namespace Edible.Web.ViewModels;

public sealed class LineaRecetaViewModel : IValidatableObject
{
    /*PROTECTED REGION ID(LineaRecetaViewModel_generated) START*/
    [Key]
    public int Id { get; set; }

    [Range(1, 100000, ErrorMessage = "La cantidad debe ser mayor que cero.")]
    public int CantidadNecesaria { get; set; }

    [Required]
    [RegularExpression("^(g|ml|ud)$", ErrorMessage = "Selecciona una unidad válida.")]
    public string UnidadMedida { get; set; } = "g";

    [UIHint("HariaAssociation")]
    [Display(Name = "Receta")]
    public int? RecetaId { get; set; }
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever, Microsoft.AspNetCore.Mvc.ModelBinding.Validation.ValidateNever]
    public List<Microsoft.AspNetCore.Mvc.Rendering.SelectListItem> RecetaOptions { get; set; } = new();
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever, UIHint("HariaAssociationLabel"), Display(Name = "Receta")]
    public string? RecetaLabel { get; set; }

    [Required(ErrorMessage = "Debes indicar {0}.")]
    [UIHint("HariaAssociation")]
    [Display(Name = "IngredienteCatalogo")]
    public int? IngredienteCatalogoId { get; set; }
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever, Microsoft.AspNetCore.Mvc.ModelBinding.Validation.ValidateNever]
    public List<Microsoft.AspNetCore.Mvc.Rendering.SelectListItem> IngredienteCatalogoOptions { get; set; } = new();
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever, Microsoft.AspNetCore.Mvc.ModelBinding.Validation.ValidateNever]
    public Dictionary<string, string> IngredienteUnidades { get; set; } = new(StringComparer.Ordinal);
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever, UIHint("HariaAssociationLabel"), Display(Name = "IngredienteCatalogo")]
    public string? IngredienteCatalogoLabel { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        foreach (var result in ValidateAdditional(validationContext)) yield return result;
    }
    /*PROTECTED REGION END*/

    /*PROTECTED REGION ID(LineaRecetaViewModel_manual) ENABLED START*/
    // Add custom properties and validation here.
    private IEnumerable<ValidationResult> ValidateAdditional(ValidationContext validationContext)
    {
        yield break;
    }

    public List<Edible.Domain.Enums.Alergenos> Alergenos { get; set; } = new();

    /*PROTECTED REGION END*/
}

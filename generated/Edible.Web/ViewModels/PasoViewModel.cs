using System.ComponentModel.DataAnnotations;

namespace Edible.Web.ViewModels;

public sealed class PasoViewModel : IValidatableObject
{
    /*PROTECTED REGION ID(PasoViewModel_generated) START*/
    [Key]
    public int Id { get; set; }

    [Required(ErrorMessage = "Debes indicar {0}.")]
    [StringLength(100, ErrorMessage = "El nombre del paso no puede superar los {1} caracteres.")]
    public string Nombre { get; set; } = string.Empty;

    [Required(ErrorMessage = "Debes indicar {0}.")]
    [StringLength(2000, ErrorMessage = "La descripción no puede superar los {1} caracteres.")]
    public string Descripcion { get; set; } = string.Empty;

    [Range(1, 500)]
    public int Orden { get; set; }

    [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever]
    public string? Imagen { get; set; }

    [DataType(DataType.Upload)]
    [System.Text.Json.Serialization.JsonIgnore]
    public Microsoft.AspNetCore.Http.IFormFile? ImagenUpload { get; set; }

    public bool EliminarImagen { get; set; }

    [UIHint("HariaAssociation")]
    [Display(Name = "Receta")]
    public int? RecetaId { get; set; }
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever, Microsoft.AspNetCore.Mvc.ModelBinding.Validation.ValidateNever]
    public List<Microsoft.AspNetCore.Mvc.Rendering.SelectListItem> RecetaOptions { get; set; } = new();
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever, UIHint("HariaAssociationLabel"), Display(Name = "Receta")]
    public string? RecetaLabel { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        foreach (var result in ValidateAdditional(validationContext)) yield return result;
    }
    /*PROTECTED REGION END*/

    /*PROTECTED REGION ID(PasoViewModel_manual) ENABLED START*/
    // Add custom properties and validation here.
    private IEnumerable<ValidationResult> ValidateAdditional(ValidationContext validationContext)
    {
        yield break;
    }

    /*PROTECTED REGION END*/
}

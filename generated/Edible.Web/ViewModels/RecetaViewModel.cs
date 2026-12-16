using System.ComponentModel.DataAnnotations;

namespace Edible.Web.ViewModels;

public sealed class RecetaViewModel : IValidatableObject
{
    /*PROTECTED REGION ID(RecetaViewModel_generated) START*/
    [Key]
    public int Id { get; set; }

    [Required(ErrorMessage = "Debes indicar {0}.")]
    [StringLength(120, ErrorMessage = "El nombre no puede superar los {1} caracteres.")]
    public string Nombre { get; set; } = string.Empty;

    [Required(ErrorMessage = "Debes indicar {0}.")]
    [StringLength(2000, ErrorMessage = "La descripción no puede superar los {1} caracteres.")]
    public string Descripcion { get; set; } = string.Empty;

    [EnumDataType(typeof(Edible.Domain.Enums.DietaEspecial), ErrorMessage = "El valor de {0} no es válido.")]
    public Edible.Domain.Enums.DietaEspecial DietaEspecial { get; set; }

    public float ValoracionMedia { get; set; }

    [Range(1, 1440, ErrorMessage = "El tiempo debe estar entre 1 y 1440 minutos.")]
    public int TiempoRealizacion { get; set; }

    [Range(1, 3, ErrorMessage = "Selecciona un nivel de dificultad.")]
    public int Dificultad { get; set; } = 1;

    [Range(1, 100, ErrorMessage = "Las raciones deben estar entre 1 y 100.")]
    public int Raciones { get; set; } = 4;

    [DataType(DataType.Upload)]
    [System.Text.Json.Serialization.JsonIgnore]
    public Microsoft.AspNetCore.Http.IFormFile? Foto1Upload { get; set; }

    [DataType(DataType.Upload)]
    [System.Text.Json.Serialization.JsonIgnore]
    public Microsoft.AspNetCore.Http.IFormFile? Foto2Upload { get; set; }

    [DataType(DataType.Upload)]
    [System.Text.Json.Serialization.JsonIgnore]
    public Microsoft.AspNetCore.Http.IFormFile? Foto3Upload { get; set; }

    public bool EliminarFoto1 { get; set; }
    public bool EliminarFoto2 { get; set; }
    public bool EliminarFoto3 { get; set; }

    [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever]
    public string? Foto1 { get; set; }

    [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever]
    public string? Foto2 { get; set; }

    [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever]
    public string? Foto3 { get; set; }

    [Required(ErrorMessage = "Debes indicar {0}.")]
    [UIHint("HariaAssociation")]
    [Display(Name = "Chef")]
    public int? ChefId { get; set; }
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever, Microsoft.AspNetCore.Mvc.ModelBinding.Validation.ValidateNever]
    public List<Microsoft.AspNetCore.Mvc.Rendering.SelectListItem> ChefOptions { get; set; } = new();
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever, Microsoft.AspNetCore.Mvc.ModelBinding.Validation.ValidateNever]
    public List<Microsoft.AspNetCore.Mvc.Rendering.SelectListItem> IngredienteOptions { get; set; } = new();
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever, Microsoft.AspNetCore.Mvc.ModelBinding.Validation.ValidateNever]
    public Dictionary<int, string> IngredienteUnidades { get; set; } = new();
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever, UIHint("HariaAssociationLabel"), Display(Name = "Chef")]
    public string? ChefLabel { get; set; }
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever]
    public string? ChefFotoPerfil { get; set; }

    // HARIA-WEB COMPOSITION {"property":"Pasos","fullName":"Edible.Web.ViewModels.PasoViewModel","fields":[{"name":"Id","type":"int","key":true},{"name":"Nombre","type":"string","key":false},{"name":"Descripcion","type":"string","key":false}]}
    [UIHint("HariaComposition")]
    [MinLength(1, ErrorMessage = "Añade al menos un paso.")]
    public List<PasoViewModel> Pasos { get; set; } = new();
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever, Microsoft.AspNetCore.Mvc.ModelBinding.Validation.ValidateNever]
    public PasoViewModel PasosTemplate { get; set; } = new();

    // HARIA-WEB COMPOSITION {"property":"Lineas","fullName":"Edible.Web.ViewModels.LineaRecetaViewModel","fields":[{"name":"Id","type":"int","key":true},{"name":"CantidadNecesaria","type":"int","key":false},{"name":"IngredienteCatalogoId","type":"int?","association":true},{"name":"IngredienteCatalogoLabel","type":"string?","readOnly":true}]}
    [UIHint("HariaComposition")]
    [MinLength(1)]
    public List<LineaRecetaViewModel> Lineas { get; set; } = new();
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever, Microsoft.AspNetCore.Mvc.ModelBinding.Validation.ValidateNever]
    public LineaRecetaViewModel LineasTemplate { get; set; } = new();

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        foreach (var result in ValidateAdditional(validationContext)) yield return result;
    }
    /*PROTECTED REGION END*/

    /*PROTECTED REGION ID(RecetaViewModel_manual) ENABLED START*/
    // Add custom properties and validation here.
    private IEnumerable<ValidationResult> ValidateAdditional(ValidationContext validationContext)
    {
        yield break;
    }

    /*PROTECTED REGION END*/
}

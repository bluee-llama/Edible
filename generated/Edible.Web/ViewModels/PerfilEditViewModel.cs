using System.ComponentModel.DataAnnotations;
using Edible.Domain.Enums;
using Microsoft.AspNetCore.Http;

namespace Edible.Web.ViewModels;

public sealed class PerfilEditViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Debes indicar tu nombre.")]
    [StringLength(60, MinimumLength = 2, ErrorMessage = "El nombre debe tener entre 2 y 60 caracteres.")]
    [Display(Name = "Nombre")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Debes indicar tu correo electrónico.")]
    [EmailAddress(ErrorMessage = "Debes indicar un correo electrónico válido.")]
    [StringLength(254)]
    [Display(Name = "Correo electrónico")]
    public string Email { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "La descripción no puede superar los 500 caracteres.")]
    [Display(Name = "Descripción")]
    public string Descripcion { get; set; } = string.Empty;

    [EnumDataType(typeof(DietaEspecial), ErrorMessage = "El tipo de dieta no es válido.")]
    public DietaEspecial Dieta { get; set; }

    public List<Alergenos> Alergenos { get; set; } = new();
    public bool EsChef { get; set; }
    public bool Publico { get; set; }
    public string? FotoPerfil { get; set; }
    public IFormFile? FotoPerfilUpload { get; set; }
    public bool EliminarFotoPerfil { get; set; }
}

using System.ComponentModel.DataAnnotations;

namespace Edible.Domain.Enums;

public enum DietaEspecial
{
    [Display(Name = "Ninguna")]
    ninguna = 0,
    [Display(Name = "Vegetariana")]
    vegetariana = 1,
    [Display(Name = "Sin Gluten")]
    sinGluten = 2,
    [Display(Name = "Sin Lactosa")]
    sinLactosa = 3,
    [Display(Name = "Vegana")]
    vegana = 4,
}
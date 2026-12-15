namespace Edible.Application.UseCases.Receta;

public sealed record RecetaIngredienteDescontado(
    int IngredienteId,
    string Nombre,
    int Cantidad,
    string UnidadMedida);

public sealed record RecetaIngredienteFaltante(
    int IngredienteId,
    string Nombre,
    int CantidadFaltante,
    string UnidadMedida);

public sealed record RecetaDescuentoNeveraResult(
    IReadOnlyList<RecetaIngredienteDescontado> Descontados,
    int EliminadosPorAgotarse,
    IReadOnlyList<RecetaIngredienteFaltante> SinStock);

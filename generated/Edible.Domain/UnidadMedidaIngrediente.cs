using System.Globalization;
using System.Text;
using Edible.Domain.Enums;

namespace Edible.Domain;

public static class UnidadMedidaIngrediente
{
    public const string Gramos = "g";
    public const string Mililitros = "ml";
    public const string Unidades = "ud";

    public static bool EsValida(string? unidad) =>
        unidad is Gramos or Mililitros or Unidades;

    public static string Inferir(string? nombre, TipoIngrediente? tipo = null)
    {
        var normalizedName = RemoveDiacritics(nombre ?? string.Empty).ToLowerInvariant();
        if (new[] { "leche", "aceite", "agua", "bebida", "zumo", "jugo", "caldo", "vinagre", "salsa" }
            .Any(normalizedName.Contains))
        {
            return Mililitros;
        }

        if (normalizedName.Contains("huevo", StringComparison.Ordinal) ||
            normalizedName.Contains("yogur", StringComparison.Ordinal) ||
            normalizedName.Contains("yogurt", StringComparison.Ordinal))
        {
            return Unidades;
        }

        var esProductoProcesado = new[] { "mermelada", "pure", "pulpa", "conserva", "deshidratad", "triturad" }
            .Any(normalizedName.Contains);
        if (!esProductoProcesado && tipo is TipoIngrediente.frutas_y_productos_a_base_de_fruta or TipoIngrediente.hortalizas_verduras_y_sus_productos)
        {
            return Unidades;
        }

        return Gramos;
    }

    public static int ConvertirCantidad(int cantidad, string unidadAnterior, string unidadNueva, float? gramosPorUnidad)
    {
        if (cantidad <= 0 || unidadAnterior == unidadNueva) return cantidad;
        if (!EsValida(unidadAnterior)) throw new ArgumentOutOfRangeException(nameof(unidadAnterior));
        if (!EsValida(unidadNueva)) throw new ArgumentOutOfRangeException(nameof(unidadNueva));

        var gramosPorUnidadValida = gramosPorUnidad is > 0 ? gramosPorUnidad.Value : 100f;
        var convertirAUnidades = unidadNueva == Unidades && unidadAnterior != Unidades;
        var cantidadConvertida = convertirAUnidades
            ? cantidad / gramosPorUnidadValida
            : unidadAnterior == Unidades && unidadNueva != Unidades
                ? cantidad * gramosPorUnidadValida
                : cantidad;

        return Math.Max(1, (int)Math.Round(cantidadConvertida, MidpointRounding.AwayFromZero));
    }

    private static string RemoveDiacritics(string value)
    {
        var decomposed = value.Normalize(NormalizationForm.FormD);
        var result = new StringBuilder(decomposed.Length);
        foreach (var character in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
                result.Append(character);
        }
        return result.ToString().Normalize(NormalizationForm.FormC);
    }
}

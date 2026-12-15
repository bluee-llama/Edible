using Edible.Domain;
using Edible.Domain.Enums;

namespace Edible.Tests.Manual;

public sealed class UnidadMedidaIngredienteTests
{
    [Fact]
    public void Inferir_UsaUnidadesCanonicasParaLiquidosPorcionesYProductosSecos()
    {
        Assert.Equal(UnidadMedidaIngrediente.Mililitros, UnidadMedidaIngrediente.Inferir("Leche Entera"));
        Assert.Equal(UnidadMedidaIngrediente.Unidades, UnidadMedidaIngrediente.Inferir("Huevo"));
        Assert.Equal(UnidadMedidaIngrediente.Unidades,
            UnidadMedidaIngrediente.Inferir("Manzana Fuji", TipoIngrediente.frutas_y_productos_a_base_de_fruta));
        Assert.Equal(UnidadMedidaIngrediente.Gramos,
            UnidadMedidaIngrediente.Inferir("Arroz Redondo", TipoIngrediente.cereales_y_productos_a_base_de_cereales));
    }

    [Fact]
    public void ConvertirCantidad_UsaGramosPorUnidadAlMigrarEntreGramosYUnidades()
    {
        Assert.Equal(2, UnidadMedidaIngrediente.ConvertirCantidad(120, "g", "ud", 60));
        Assert.Equal(180, UnidadMedidaIngrediente.ConvertirCantidad(3, "ud", "g", 60));
        Assert.Equal(250, UnidadMedidaIngrediente.ConvertirCantidad(250, "g", "ml", 100));
    }
}

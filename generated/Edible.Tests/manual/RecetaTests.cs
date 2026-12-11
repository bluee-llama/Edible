using Xunit;
using Edible.Application.Exceptions;
using Edible.Application.UseCases.Receta;
using Edible.Domain.Entities;
using Edible.Domain.Enums;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;

namespace Edible.Tests.Manual;

public class RecetaTests
{
    [Fact]
    public async Task ComprobarIngredientesDisponibles_StockSuficiente_DevuelveRecetaYConfirma()
    {
        // Arrange
        await using var scenario = await TestFixture.CreateScenarioAsync();
        
        // Creamos el ciclo de Nevera y Usuario guardando primero el contenedor principal con cascada
        var chef = await RecetaScenarioHelper.CrearChefAsync(scenario.UnitOfWork, "ChefTest");
        var nevera = chef.Nevera;

        var ingrediente = new Ingrediente { Nombre = "Huevos" };
        await scenario.UnitOfWork.IngredienteRepository.SaveAsync(ingrediente);

        var ingNevera = new IngredienteNevera { Cantidad = 6, FechaCaducidad = DateTime.UtcNow.AddDays(5), IngredienteCatalogo = ingrediente, Nevera = nevera };
        await scenario.UnitOfWork.IngredienteNeveraRepository.SaveAsync(ingNevera);

        var receta = new Receta { Nombre = "Tortilla", Descripcion = "Rica", DietaEspecial = DietaEspecial.ninguna, ValoracionMedia = 5.0f, Chef = chef };
        await scenario.UnitOfWork.RecetaRepository.SaveAsync(receta);

        var linea = new LineaReceta { CantidadNecesaria = 4, IngredienteCatalogo = ingrediente, Receta = receta };
        await scenario.UnitOfWork.LineaRecetaRepository.SaveAsync(linea);

        var useCase = new RecetaUseCase(scenario.UnitOfWork);

        // Act
        var resultado = await useCase.ComprobarIngredientesDisponiblesAsync("Tortilla", "Desc", DietaEspecial.ninguna, 5.0f, chef.Id);
        
        // Assert
        Assert.NotNull(resultado);
        Assert.Equal("Tortilla", resultado.Nombre);
    }

    [Fact]
    public async Task ComprobarIngredientesDisponibles_SinStock_LanzaModelException()
    {
        // Arrange
        await using var scenario = await TestFixture.CreateScenarioAsync();
        
        var chef = await RecetaScenarioHelper.CrearChefAsync(scenario.UnitOfWork, "ChefTest");
        var nevera = chef.Nevera;

        var ingrediente = new Ingrediente { Nombre = "Huevos" };
        await scenario.UnitOfWork.IngredienteRepository.SaveAsync(ingrediente);

        var ingNevera = new IngredienteNevera { Cantidad = 2, FechaCaducidad = DateTime.UtcNow.AddDays(5), IngredienteCatalogo = ingrediente, Nevera = nevera };
        await scenario.UnitOfWork.IngredienteNeveraRepository.SaveAsync(ingNevera);

        var receta = new Receta { Nombre = "Tortilla", Descripcion = "Rica", DietaEspecial = DietaEspecial.ninguna, Chef = chef };
        await scenario.UnitOfWork.RecetaRepository.SaveAsync(receta);

        var linea = new LineaReceta { CantidadNecesaria = 4, IngredienteCatalogo = ingrediente, Receta = receta };
        await scenario.UnitOfWork.LineaRecetaRepository.SaveAsync(linea);

        var useCase = new RecetaUseCase(scenario.UnitOfWork);

        // Act & Assert
        await Assert.ThrowsAsync<ModelException>(() => 
            useCase.ComprobarIngredientesDisponiblesAsync("Tortilla", "Desc", DietaEspecial.ninguna, 5.0f, chef.Id));
    }

    [Fact]
    public async Task ComprobarIngredientesDisponibles_ComparaUnidadesDirectamenteConLaNevera()
    {
        await using var scenario = await TestFixture.CreateScenarioAsync();
        var chef = await RecetaScenarioHelper.CrearChefAsync(scenario.UnitOfWork, "ChefUnidades");
        var ingrediente = new Ingrediente { Nombre = "Huevos" };
        await scenario.UnitOfWork.IngredienteRepository.SaveAsync(ingrediente);
        await scenario.UnitOfWork.IngredienteNeveraRepository.SaveAsync(new IngredienteNevera
        {
            Cantidad = 3,
            FechaCaducidad = DateTime.UtcNow.AddDays(5),
            IngredienteCatalogo = ingrediente,
            Nevera = chef.Nevera
        });

        var receta = new Receta { Nombre = "Tortilla unidades", Descripcion = "Test", Chef = chef };
        receta.Lineas.Add(new LineaReceta
        {
            CantidadNecesaria = 3,
            UnidadMedida = "ud",
            IngredienteCatalogo = ingrediente,
            Receta = receta
        });
        await scenario.UnitOfWork.RecetaRepository.SaveAsync(receta);

        var useCase = new RecetaUseCase(scenario.UnitOfWork);
        var result = await useCase.ComprobarIngredientesDisponiblesAsync(
            receta.Nombre, receta.Descripcion, DietaEspecial.ninguna, 0, chef.Id);

        Assert.Equal(receta.Id, result.Id);
    }

    [Fact]
    public async Task RecetasPorNevera_ComparaUnidadesDirectamente()
    {
        await using var scenario = await TestFixture.CreateScenarioAsync();
        var chef = await RecetaScenarioHelper.CrearChefAsync(scenario.UnitOfWork, "ChefNeveraUnidades");
        var ingrediente = new Ingrediente { Nombre = "Huevos" };
        await scenario.UnitOfWork.IngredienteRepository.SaveAsync(ingrediente);
        await scenario.UnitOfWork.IngredienteNeveraRepository.SaveAsync(new IngredienteNevera
        {
            Cantidad = 3,
            FechaCaducidad = DateTime.UtcNow.AddDays(5),
            IngredienteCatalogo = ingrediente,
            Nevera = chef.Nevera
        });

        var recetaDisponible = new Receta { Nombre = "Tortilla disponible", Chef = chef };
        recetaDisponible.Lineas.Add(new LineaReceta
        {
            CantidadNecesaria = 3,
            UnidadMedida = "ud",
            IngredienteCatalogo = ingrediente,
            Receta = recetaDisponible
        });
        await scenario.UnitOfWork.RecetaRepository.SaveAsync(recetaDisponible);

        var recetaSinStock = new Receta { Nombre = "Tortilla sin stock", Chef = chef };
        recetaSinStock.Lineas.Add(new LineaReceta
        {
            CantidadNecesaria = 4,
            UnidadMedida = "ud",
            IngredienteCatalogo = ingrediente,
            Receta = recetaSinStock
        });
        await scenario.UnitOfWork.RecetaRepository.SaveAsync(recetaSinStock);

        var results = await scenario.UnitOfWork.RecetaRepository.RecetasPorNeveraAsync(chef.Nevera.Id);

        Assert.Contains(results, receta => receta.Id == recetaDisponible.Id);
        Assert.DoesNotContain(results, receta => receta.Id == recetaSinStock.Id);
    }

    [Fact]
    public async Task ReadGuardadasAsync_SoloDevuelveRecetasGuardadasPorEseUsuario()
    {
        await using var scenario = await TestFixture.CreateScenarioAsync();
        var usuario = await RecetaScenarioHelper.CrearUsuarioAsync(scenario.UnitOfWork, "UsuarioGuardadas");
        var chef = await RecetaScenarioHelper.CrearChefAsync(scenario.UnitOfWork, "ChefGuardadas");
        var guardada = new Receta { Nombre = "Guardada", Chef = chef };
        var noGuardada = new Receta { Nombre = "No guardada", Chef = chef };
        await scenario.UnitOfWork.RecetaRepository.SaveAsync(guardada);
        await scenario.UnitOfWork.RecetaRepository.SaveAsync(noGuardada);
        await scenario.UnitOfWork.RecetaRepository.ToggleGuardadaAsync(guardada.Id, usuario.Id);

        var results = await scenario.UnitOfWork.RecetaRepository.ReadGuardadasAsync(usuario.Id);

        var result = Assert.Single(results);
        Assert.Equal(guardada.Id, result.Id);
    }

    [Fact]
    public async Task SetUsuarioChefStatusAsync_PromueveYPermiteVolverASerUsuarioSinRecetas()
    {
        await using var scenario = await TestFixture.CreateScenarioAsync();
        var usuario = await RecetaScenarioHelper.CrearUsuarioAsync(scenario.UnitOfWork, "UsuarioPromocion");

        await scenario.UnitOfWork.BeginTransactionAsync();
        await scenario.UnitOfWork.ChefRepository.SetUsuarioChefStatusAsync(usuario.Id, true);
        await scenario.UnitOfWork.CommitAsync();

        await using (var verification = new Edible.Infrastructure.Data.EdibleDbContext(scenario.Options))
            Assert.True(await verification.Set<Chef>().AnyAsync(chef => chef.Id == usuario.Id));

        await scenario.UnitOfWork.BeginTransactionAsync();
        await scenario.UnitOfWork.ChefRepository.SetUsuarioChefStatusAsync(usuario.Id, false);
        await scenario.UnitOfWork.CommitAsync();

        await using var finalVerification = new Edible.Infrastructure.Data.EdibleDbContext(scenario.Options);
        Assert.False(await finalVerification.Set<Chef>().AnyAsync(chef => chef.Id == usuario.Id));
    }

    [Fact]
    public async Task SetUsuarioChefStatusAsync_NoPermiteDejarDeSerChefConRecetasPublicadas()
    {
        await using var scenario = await TestFixture.CreateScenarioAsync();
        var chef = await RecetaScenarioHelper.CrearChefAsync(scenario.UnitOfWork, "ChefConRecetas");
        await scenario.UnitOfWork.RecetaRepository.SaveAsync(new Receta { Nombre = "Receta propia", Chef = chef });

        await scenario.UnitOfWork.BeginTransactionAsync();
        var error = await Assert.ThrowsAsync<InvalidOperationException>(
            () => scenario.UnitOfWork.ChefRepository.SetUsuarioChefStatusAsync(chef.Id, false));
        await scenario.UnitOfWork.RollbackAsync();

        Assert.Contains("recetas publicadas", error.Message);
        await using var verification = new Edible.Infrastructure.Data.EdibleDbContext(scenario.Options);
        Assert.True(await verification.Set<Chef>().AnyAsync(item => item.Id == chef.Id));
    }

    [Fact]
    public async Task BuscarNombre_ReadFilter_DevuelveSoloRecetasCoincidentes()
    {
        // Arrange
        await using var scenario = await TestFixture.CreateScenarioAsync();
        
        var chef = await RecetaScenarioHelper.CrearChefAsync(scenario.UnitOfWork, "ChefTest");
        var nevera = chef.Nevera;

        var receta1 = new Receta { Nombre = "Tortilla de patatas", Chef = chef };
        var receta2 = new Receta { Nombre = "Sopa de ajo", Chef = chef };
        
        await scenario.UnitOfWork.RecetaRepository.SaveAsync(receta1);
        await scenario.UnitOfWork.RecetaRepository.SaveAsync(receta2);
        
        // Act
        var resultados = await scenario.UnitOfWork.RecetaRepository.BuscarNombreAsync("Tortilla");
        
        // Assert
        Assert.Single(resultados);
        Assert.Contains("Tortilla", resultados.First().Nombre);
    }

    [Fact]
    public async Task RecetasPorNevera_ReadFilter_EjecutaCorrectamente()
    {
        // Arrange
        await using var scenario = await TestFixture.CreateScenarioAsync();
        
        var usuario = await RecetaScenarioHelper.CrearUsuarioAsync(scenario.UnitOfWork, "UsuarioTest");
        var nevera = usuario.Nevera;
        
        // Act
        var resultados = await scenario.UnitOfWork.RecetaRepository.RecetasPorNeveraAsync(nevera.Id);
        
        // Assert
        Assert.NotNull(resultados);
    }
}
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
    public async Task DescontarIngredientesNevera_ConsumeEnOrdenFefoAgrupaLineasYEliminaLotesAgotados()
    {
        await using var scenario = await TestFixture.CreateScenarioAsync();
        var chef = await RecetaScenarioHelper.CrearChefAsync(scenario.UnitOfWork, "ChefConsumo");
        var otroChef = await RecetaScenarioHelper.CrearChefAsync(scenario.UnitOfWork, "ChefOtraNevera");
        var ingrediente = await RecetaScenarioHelper.CrearIngredienteAsync(scenario.UnitOfWork, "Harina");
        var receta = new Receta { Nombre = "Pan", Descripcion = "Test", Chef = chef };
        receta.Lineas.Add(new LineaReceta
        {
            CantidadNecesaria = 100,
            UnidadMedida = ingrediente.UnidadMedida,
            IngredienteCatalogo = ingrediente,
            Receta = receta
        });
        receta.Lineas.Add(new LineaReceta
        {
            CantidadNecesaria = 50,
            UnidadMedida = ingrediente.UnidadMedida,
            IngredienteCatalogo = ingrediente,
            Receta = receta
        });
        await scenario.UnitOfWork.RecetaRepository.SaveAsync(receta);

        var loteAntiguo = new IngredienteNevera
        {
            Cantidad = 100,
            FechaCaducidad = DateTime.Today.AddDays(1),
            IngredienteCatalogo = ingrediente,
            Nevera = chef.Nevera
        };
        var loteReciente = new IngredienteNevera
        {
            Cantidad = 80,
            FechaCaducidad = DateTime.Today.AddDays(5),
            IngredienteCatalogo = ingrediente,
            Nevera = chef.Nevera
        };
        var loteAjeno = new IngredienteNevera
        {
            Cantidad = 100,
            FechaCaducidad = DateTime.Today,
            IngredienteCatalogo = ingrediente,
            Nevera = otroChef.Nevera
        };
        await scenario.UnitOfWork.IngredienteNeveraRepository.SaveAsync(loteAntiguo);
        await scenario.UnitOfWork.IngredienteNeveraRepository.SaveAsync(loteReciente);
        await scenario.UnitOfWork.IngredienteNeveraRepository.SaveAsync(loteAjeno);

        var useCase = new RecetaUseCase(scenario.UnitOfWork);
        var result = await useCase.DescontarIngredientesNeveraAsync(receta.Id, chef.Id);

        Assert.Equal(150, Assert.Single(result.Descontados).Cantidad);
        Assert.Equal(1, result.EliminadosPorAgotarse);
        Assert.Empty(result.SinStock);

        await using var verify = scenario.CreateFreshUnitOfWork();
        var remaining = (await verify.IngredienteNeveraRepository.ReadAllAsync()).ToList();
        var loteRestante = Assert.Single(remaining, item => item.Nevera.Id == chef.Nevera.Id);
        Assert.Equal(loteReciente.Id, loteRestante.Id);
        Assert.Equal(30, loteRestante.Cantidad);
        Assert.Contains(remaining, item => item.Id == loteAjeno.Id && item.Cantidad == 100);
    }

    [Fact]
    public async Task AnadirIngredientesAListaCompra_AgrupaLineasYGuardaCantidadesEnListaDelUsuario()
    {
        await using var scenario = await TestFixture.CreateScenarioAsync();
        var chef = await RecetaScenarioHelper.CrearChefAsync(scenario.UnitOfWork, "ChefLista");
        var usuario = await RecetaScenarioHelper.CrearUsuarioAsync(scenario.UnitOfWork, "UsuarioLista");
        var harina = await RecetaScenarioHelper.CrearIngredienteAsync(scenario.UnitOfWork, "Harina");
        var huevos = await RecetaScenarioHelper.CrearIngredienteAsync(scenario.UnitOfWork, "Huevos");
        var receta = new Receta
        {
            Nombre = "Masa",
            Descripcion = "Receta para probar la lista",
            Chef = chef
        };
        receta.Lineas.Add(new LineaReceta
        {
            CantidadNecesaria = 200,
            UnidadMedida = harina.UnidadMedida,
            IngredienteCatalogo = harina,
            Receta = receta
        });
        receta.Lineas.Add(new LineaReceta
        {
            CantidadNecesaria = 100,
            UnidadMedida = harina.UnidadMedida,
            IngredienteCatalogo = harina,
            Receta = receta
        });
        receta.Lineas.Add(new LineaReceta
        {
            CantidadNecesaria = 3,
            UnidadMedida = huevos.UnidadMedida,
            IngredienteCatalogo = huevos,
            Receta = receta
        });
        await scenario.UnitOfWork.RecetaRepository.SaveAsync(receta);

        var total = await new RecetaUseCase(scenario.UnitOfWork)
            .AnadirIngredientesAListaCompraAsync(receta.Id, usuario.Id);

        Assert.Equal(2, total);
        await using var fresh = scenario.CreateFreshUnitOfWork();
        var items = await fresh.IngredienteCompraRepository.ReadAllAsync();
        Assert.Equal(2, items.Count);
        Assert.All(items, item =>
        {
            Assert.Equal(usuario.ListaCompra.Id, item.ListaCompra.Id);
            Assert.Equal(usuario.Nevera.Id, item.Nevera.Id);
            Assert.False(item.Comprado);
        });
        Assert.Equal(300, items.Single(item => item.IngredienteCatalogo.Id == harina.Id).Cantidad);
        Assert.Equal(3, items.Single(item => item.IngredienteCatalogo.Id == huevos.Id).Cantidad);
    }

    [Fact]
    public async Task DescontarIngredientesNevera_StockParcialDescuentaLoDisponibleYDevuelveFaltante()
    {
        await using var scenario = await TestFixture.CreateScenarioAsync();
        var chef = await RecetaScenarioHelper.CrearChefAsync(scenario.UnitOfWork, "ChefStockParcial");
        var ingrediente = await RecetaScenarioHelper.CrearIngredienteAsync(scenario.UnitOfWork, "Leche");
        ingrediente.UnidadMedida = "ml";
        await scenario.UnitOfWork.IngredienteRepository.SaveAsync(ingrediente);
        var receta = new Receta { Nombre = "Crema", Descripcion = "Test", Chef = chef };
        receta.Lineas.Add(new LineaReceta
        {
            CantidadNecesaria = 200,
            UnidadMedida = "ml",
            IngredienteCatalogo = ingrediente,
            Receta = receta
        });
        await scenario.UnitOfWork.RecetaRepository.SaveAsync(receta);
        await scenario.UnitOfWork.IngredienteNeveraRepository.SaveAsync(new IngredienteNevera
        {
            Cantidad = 75,
            FechaCaducidad = DateTime.Today.AddDays(3),
            IngredienteCatalogo = ingrediente,
            Nevera = chef.Nevera
        });

        var useCase = new RecetaUseCase(scenario.UnitOfWork);
        var result = await useCase.DescontarIngredientesNeveraAsync(receta.Id, chef.Id);

        Assert.Equal(75, Assert.Single(result.Descontados).Cantidad);
        var faltante = Assert.Single(result.SinStock);
        Assert.Equal(125, faltante.CantidadFaltante);
        Assert.Equal("ml", faltante.UnidadMedida);
        Assert.Equal(1, result.EliminadosPorAgotarse);
    }

    [Fact]
    public async Task ComprobarIngredientesDisponibles_ComparaUnidadesDirectamenteConLaNevera()
    {
        await using var scenario = await TestFixture.CreateScenarioAsync();
        var chef = await RecetaScenarioHelper.CrearChefAsync(scenario.UnitOfWork, "ChefUnidades");
        var ingrediente = new Ingrediente { Nombre = "Huevos", UnidadMedida = "ud" };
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
        var ingrediente = new Ingrediente { Nombre = "Huevos", UnidadMedida = "ud" };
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
    public async Task RecetasPorNevera_NoIncluyeRecetasConUnidadDistintaALaDelCatalogo()
    {
        await using var scenario = await TestFixture.CreateScenarioAsync();
        var chef = await RecetaScenarioHelper.CrearChefAsync(scenario.UnitOfWork, "ChefUnidadInvalida");
        var ingrediente = new Ingrediente { Nombre = "Huevo", UnidadMedida = "ud" };
        await scenario.UnitOfWork.IngredienteRepository.SaveAsync(ingrediente);
        await scenario.UnitOfWork.IngredienteNeveraRepository.SaveAsync(new IngredienteNevera
        {
            Cantidad = 200,
            FechaCaducidad = DateTime.UtcNow.AddDays(5),
            IngredienteCatalogo = ingrediente,
            Nevera = chef.Nevera
        });

        var receta = new Receta { Nombre = "Receta unidad incorrecta", Chef = chef };
        receta.Lineas.Add(new LineaReceta
        {
            CantidadNecesaria = 100,
            UnidadMedida = "g",
            IngredienteCatalogo = ingrediente,
            Receta = receta
        });
        await scenario.UnitOfWork.RecetaRepository.SaveAsync(receta);

        var results = await scenario.UnitOfWork.RecetaRepository.RecetasPorNeveraAsync(chef.Nevera.Id);

        Assert.DoesNotContain(results, item => item.Id == receta.Id);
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

    [Fact]
    public async Task DestroyReceta_ConIngredienteNeveraVinculado_NoFallaYDesvinculaReceta()
    {
        await using var scenario = await TestFixture.CreateScenarioAsync();
        var usuario = await RecetaScenarioHelper.CrearUsuarioAsync(scenario.UnitOfWork, "UsuarioVinculoReceta");
        var chef = await RecetaScenarioHelper.CrearChefAsync(scenario.UnitOfWork, "ChefVinculoReceta");
        var ingrediente = new Ingrediente { Nombre = "Sample Ingrediente Test" };
        await scenario.UnitOfWork.IngredienteRepository.SaveAsync(ingrediente);

        var receta = new Receta { Nombre = "Sample Receta Test", Descripcion = "Desc", Chef = chef };
        await scenario.UnitOfWork.RecetaRepository.SaveAsync(receta);

        var ingNevera = new IngredienteNevera
        {
            Cantidad = 5,
            FechaCaducidad = DateTime.UtcNow.AddDays(5),
            IngredienteCatalogo = ingrediente,
            Nevera = usuario.Nevera,
            Receta = receta
        };
        await scenario.UnitOfWork.IngredienteNeveraRepository.SaveAsync(ingNevera);

        // Usamos un contexto nuevo sin cargar IngredientesDisponibles en memoria (mismo caso que RecetaController.DeleteConfirmed).
        await using (var deleteCtx = new Edible.Infrastructure.Data.EdibleDbContext(scenario.Options))
        await using (var deleteUow = new Edible.Infrastructure.UnitOfWork(deleteCtx))
        {
            var service = new Edible.Application.Services.RecetaService(deleteUow);
            await service.DestroyAsync(receta.Id);
        }

        await using var verifyCtx = new Edible.Infrastructure.Data.EdibleDbContext(scenario.Options);
        await using var verifyUow = new Edible.Infrastructure.UnitOfWork(verifyCtx);
        Assert.Null(await verifyUow.RecetaRepository.ReadAsync(receta.Id));
        var stockRestante = await verifyUow.IngredienteNeveraRepository.ReadAsync(ingNevera.Id);
        Assert.NotNull(stockRestante);
        Assert.Null(stockRestante!.Receta);
    }

    [Fact]
    public async Task DestroyChef_ConRecetaVinculadaAIngredienteNevera_NoFallaYDesvinculaReceta()
    {
        await using var scenario = await TestFixture.CreateScenarioAsync();
        var usuario = await RecetaScenarioHelper.CrearUsuarioAsync(scenario.UnitOfWork, "UsuarioVinculoChef");
        var chef = await RecetaScenarioHelper.CrearChefAsync(scenario.UnitOfWork, "Sample Chef Test");
        var ingrediente = new Ingrediente { Nombre = "Ingrediente Chef Test" };
        await scenario.UnitOfWork.IngredienteRepository.SaveAsync(ingrediente);

        var receta = new Receta { Nombre = "Receta De Chef Test", Descripcion = "Desc", Chef = chef };
        await scenario.UnitOfWork.RecetaRepository.SaveAsync(receta);

        var ingNevera = new IngredienteNevera
        {
            Cantidad = 3,
            FechaCaducidad = DateTime.UtcNow.AddDays(5),
            IngredienteCatalogo = ingrediente,
            Nevera = usuario.Nevera,
            Receta = receta
        };
        await scenario.UnitOfWork.IngredienteNeveraRepository.SaveAsync(ingNevera);

        await using (var deleteCtx = new Edible.Infrastructure.Data.EdibleDbContext(scenario.Options))
        await using (var deleteUow = new Edible.Infrastructure.UnitOfWork(deleteCtx))
        {
            var chefService = new Edible.Application.Services.ChefService(deleteUow);
            await chefService.DestroyAsync(chef.Id);
        }

        await using var verifyCtx = new Edible.Infrastructure.Data.EdibleDbContext(scenario.Options);
        await using var verifyUow = new Edible.Infrastructure.UnitOfWork(verifyCtx);
        Assert.Null(await verifyUow.ChefRepository.ReadAsync(chef.Id));
        Assert.Null(await verifyUow.RecetaRepository.ReadAsync(receta.Id));
        var stockRestante = await verifyUow.IngredienteNeveraRepository.ReadAsync(ingNevera.Id);
        Assert.NotNull(stockRestante);
        Assert.Null(stockRestante!.Receta);
    }

    [Fact]
    public async Task DestroyNeveraDeChef_ConRecetaVinculadaAIngredienteNevera_NoFallaYDesvinculaReceta()
    {
        await using var scenario = await TestFixture.CreateScenarioAsync();
        var usuario = await RecetaScenarioHelper.CrearUsuarioAsync(scenario.UnitOfWork, "UsuarioVinculoNevera");
        var chef = await RecetaScenarioHelper.CrearChefAsync(scenario.UnitOfWork, "ChefVinculoNevera");
        var neveraChefId = chef.Nevera.Id;
        var ingrediente = new Ingrediente { Nombre = "Ingrediente Nevera Test" };
        await scenario.UnitOfWork.IngredienteRepository.SaveAsync(ingrediente);

        var receta = new Receta { Nombre = "Receta Nevera Test", Descripcion = "Desc", Chef = chef };
        await scenario.UnitOfWork.RecetaRepository.SaveAsync(receta);

        var ingNevera = new IngredienteNevera
        {
            Cantidad = 2,
            FechaCaducidad = DateTime.UtcNow.AddDays(5),
            IngredienteCatalogo = ingrediente,
            Nevera = usuario.Nevera,
            Receta = receta
        };
        await scenario.UnitOfWork.IngredienteNeveraRepository.SaveAsync(ingNevera);

        await using (var deleteCtx = new Edible.Infrastructure.Data.EdibleDbContext(scenario.Options))
        await using (var deleteUow = new Edible.Infrastructure.UnitOfWork(deleteCtx))
        {
            var neveraService = new Edible.Application.Services.NeveraService(deleteUow);
            await neveraService.DestroyAsync(neveraChefId);
        }

        await using var verifyCtx = new Edible.Infrastructure.Data.EdibleDbContext(scenario.Options);
        await using var verifyUow = new Edible.Infrastructure.UnitOfWork(verifyCtx);
        Assert.Null(await verifyUow.NeveraRepository.ReadAsync(neveraChefId));
        Assert.Null(await verifyUow.RecetaRepository.ReadAsync(receta.Id));
        var stockRestante = await verifyUow.IngredienteNeveraRepository.ReadAsync(ingNevera.Id);
        Assert.NotNull(stockRestante);
        Assert.Null(stockRestante!.Receta);
    }
}
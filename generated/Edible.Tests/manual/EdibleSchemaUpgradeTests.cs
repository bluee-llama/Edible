using Edible.Infrastructure.Data;
using Edible.Domain.Enums;
using System.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Edible.Infrastructure.Repositories;

namespace Edible.Tests.Manual;

public sealed class EdibleSchemaUpgradeTests
{
    [Fact]
    public async Task UpgradeRecipeFieldsAsync_AddsFieldsAndKeepsExistingStepOrder_WhenRunMoreThanOnce()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using (var command = connection.CreateCommand())
        {
            command.CommandText = """
                CREATE TABLE "Receta" ("id" INTEGER PRIMARY KEY);
                CREATE TABLE "Paso" ("id" INTEGER PRIMARY KEY, "nombre" TEXT NOT NULL, "descripcion" TEXT NOT NULL);
                INSERT INTO "Paso" ("id", "nombre", "descripcion") VALUES (7, 'Paso existente', 'Descripción');
                CREATE TABLE "LineaReceta" ("id" INTEGER PRIMARY KEY, "cantidadNecesaria" INTEGER NOT NULL);
                CREATE TABLE "Ingrediente" ("id" INTEGER PRIMARY KEY, "nombre" TEXT NOT NULL);
                CREATE TABLE "Usuario" ("id" INTEGER PRIMARY KEY);
                INSERT INTO "Usuario" ("id") VALUES (1);
                """;
            await command.ExecuteNonQueryAsync();
        }

        var options = new DbContextOptionsBuilder<EdibleDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new EdibleDbContext(options);

        await EdibleSchemaUpgrade.UpgradeRecipeFieldsAsync(context);
        await EdibleSchemaUpgrade.UpgradeRecipeFieldsAsync(context);
        if (connection.State == ConnectionState.Closed)
            await connection.OpenAsync();

        var columns = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
        foreach (var table in new[] { "Receta", "Paso", "LineaReceta", "Usuario" })
        {
            await using var command = connection.CreateCommand();
            command.CommandText = $"PRAGMA table_info(\"{table}\");";
            await using var reader = await command.ExecuteReaderAsync();
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            while (await reader.ReadAsync()) names.Add(reader.GetString(1));
            columns.Add(table, names);
        }

        Assert.Contains("raciones", columns["Receta"]);
        Assert.Contains("foto1", columns["Receta"]);
        Assert.Contains("foto2", columns["Receta"]);
        Assert.Contains("foto3", columns["Receta"]);
        Assert.Contains("orden", columns["Paso"]);
        Assert.Contains("imagen", columns["Paso"]);
        Assert.Contains("unidadMedida", columns["LineaReceta"]);
        Assert.Contains("email", columns["Usuario"]);
        Assert.Contains("descripcion", columns["Usuario"]);
        Assert.Contains("fotoPerfil", columns["Usuario"]);
        Assert.Contains("alergenosPerfil", columns["Usuario"]);
        Assert.Contains("nameKey", columns["Usuario"]);
        Assert.NotEmpty(await ReadColumnsAsync(connection, "RecetaGuardada"));
        Assert.NotEmpty(await ReadColumnsAsync(connection, "ComentarioMeGusta"));
        Assert.NotEmpty(await ReadColumnsAsync(connection, "UsuarioSeguimiento"));

        await using var orderCommand = connection.CreateCommand();
        orderCommand.CommandText = "SELECT \"orden\" FROM \"Paso\" WHERE \"id\" = 7;";
        Assert.Equal(7L, (long)(await orderCommand.ExecuteScalarAsync())!);

        await using var emailCommand = connection.CreateCommand();
        emailCommand.CommandText = "INSERT INTO \"Usuario\" (\"id\", \"email\") VALUES (2, 'test@example.com');";
        await emailCommand.ExecuteNonQueryAsync();
        emailCommand.CommandText = "INSERT INTO \"Usuario\" (\"id\", \"email\") VALUES (3, 'TEST@example.com');";
        await Assert.ThrowsAsync<SqliteException>(() => emailCommand.ExecuteNonQueryAsync());
    }

    [Fact]
    public async Task ReadByEmailAsync_TrimsAndMatchesWithoutCaseSensitivity()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<EdibleDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new EdibleDbContext(options);
        await context.Database.EnsureCreatedAsync();
        await using (var command = connection.CreateCommand())
        {
            command.CommandText = """
                INSERT INTO "Nevera" ("id") VALUES (1);
                INSERT INTO "ListaCompra" ("id") VALUES (1);
                INSERT INTO "Usuario" ("id", "name", "email", "password", "publico", "dieta", "NeveraId", "ListaCompraId")
                VALUES (1, 'Hugo', 'hugo@example.com', 'hashed-password', 1, 0, 1, 1);
                """;
            await command.ExecuteNonQueryAsync();
        }

        var repository = new UsuarioRepository(context);

        var user = await repository.ReadByEmailAsync("  HUGO@example.com  ");

        Assert.NotNull(user);
        Assert.Equal(1, user.Id);
        Assert.NotNull(user.Nevera);
        Assert.NotNull(user.ListaCompra);
    }

    [Fact]
    public async Task UpgradeRecipeFieldsAsync_BackfillsMissingEmailsWithoutDuplicates()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using (var command = connection.CreateCommand())
        {
            command.CommandText = """
                CREATE TABLE "Receta" ("id" INTEGER PRIMARY KEY);
                CREATE TABLE "Paso" ("id" INTEGER PRIMARY KEY, "nombre" TEXT NOT NULL, "descripcion" TEXT NOT NULL);
                CREATE TABLE "LineaReceta" ("id" INTEGER PRIMARY KEY, "cantidadNecesaria" INTEGER NOT NULL);
                CREATE TABLE "Ingrediente" ("id" INTEGER PRIMARY KEY, "nombre" TEXT NOT NULL);
                CREATE TABLE "Usuario" ("id" INTEGER PRIMARY KEY, "name" TEXT NOT NULL, "email" TEXT NULL);
                INSERT INTO "Usuario" ("id", "name", "email") VALUES (1, 'Sample Usuario Name', NULL);
                INSERT INTO "Usuario" ("id", "name", "email") VALUES (2, 'Sample Chef Name', NULL);
                INSERT INTO "Usuario" ("id", "name", "email") VALUES (3, 'marta', NULL);
                INSERT INTO "Usuario" ("id", "name", "email") VALUES (4, 'chef_pepe', '');
                INSERT INTO "Usuario" ("id", "name", "email") VALUES (5, 'admin', NULL);
                INSERT INTO "Usuario" ("id", "name", "email") VALUES (6, 'marta', NULL);
                INSERT INTO "Usuario" ("id", "name", "email") VALUES (7, 'custom', 'custom@example.com');
                """;
            await command.ExecuteNonQueryAsync();
        }

        var options = new DbContextOptionsBuilder<EdibleDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new EdibleDbContext(options);

        await EdibleSchemaUpgrade.UpgradeRecipeFieldsAsync(context);
        await EdibleSchemaUpgrade.UpgradeRecipeFieldsAsync(context);
        if (connection.State == ConnectionState.Closed)
            await connection.OpenAsync();

        var emails = new Dictionary<long, string>();
        await using (var readCmd = connection.CreateCommand())
        {
            readCmd.CommandText = "SELECT \"id\", \"email\" FROM \"Usuario\" ORDER BY \"id\";";
            await using var reader = await readCmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
                emails[reader.GetInt64(0)] = reader.GetString(1);
        }

        Assert.Equal("sample.usuario@edible.com", emails[1]);
        Assert.Equal("sample.chef@edible.com", emails[2]);
        Assert.Equal("marta@edible.com", emails[3]);
        Assert.Equal("chef_pepe@edible.com", emails[4]);
        Assert.Equal("admin@edible.com", emails[5]);
        Assert.Equal("marta2@edible.com", emails[6]);
        Assert.Equal("custom@example.com", emails[7]);

        await using var nameKeysCommand = connection.CreateCommand();
        nameKeysCommand.CommandText = "SELECT COUNT(DISTINCT \"nameKey\") FROM \"Usuario\";";
        Assert.Equal(7L, (long)(await nameKeysCommand.ExecuteScalarAsync())!);

        await using var duplicateNameCommand = connection.CreateCommand();
        duplicateNameCommand.CommandText = "SELECT COUNT(*) FROM \"Usuario\" WHERE \"name\" = 'marta';";
        Assert.Equal(2L, (long)(await duplicateNameCommand.ExecuteScalarAsync())!);
    }

    [Fact]
    public async Task UsuarioRepository_HandlesNameAvailabilityAndFollowLifecycle()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<EdibleDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new EdibleDbContext(options);
        await context.Database.EnsureCreatedAsync();

        var ana = new Edible.Domain.Entities.Usuario
        {
            Name = "Ana",
            NameKey = Edible.Domain.Entities.Usuario.NormalizeName("Ana"),
            Email = "ana@example.com",
            Password = "hashed-password",
            Publico = true,
            Nevera = new Edible.Domain.Entities.Nevera(),
            ListaCompra = new Edible.Domain.Entities.ListaCompra()
        };
        var bea = new Edible.Domain.Entities.Usuario
        {
            Name = "Bea",
            NameKey = Edible.Domain.Entities.Usuario.NormalizeName("Bea"),
            Email = "bea@example.com",
            Password = "hashed-password",
            Publico = true,
            Nevera = new Edible.Domain.Entities.Nevera(),
            ListaCompra = new Edible.Domain.Entities.ListaCompra()
        };
        context.Set<Edible.Domain.Entities.Usuario>().AddRange(ana, bea);
        await context.SaveChangesAsync();

        var repository = new UsuarioRepository(context);

        Assert.True(await repository.NameExistsAsync("  aNA "));
        Assert.False(await repository.NameExistsAsync("Ana", ana.Id));
        await repository.FollowAsync(ana.Id, bea.Id);

        Assert.True(await repository.IsFollowingAsync(ana.Id, bea.Id));
        Assert.Equal((1, 0), await repository.ReadFollowCountsAsync(bea.Id));
        Assert.Equal((0, 1), await repository.ReadFollowCountsAsync(ana.Id));

        await repository.RemoveFollowersAsync(bea.Id);
        Assert.False(await repository.IsFollowingAsync(ana.Id, bea.Id));
        Assert.Equal((0, 0), await repository.ReadFollowCountsAsync(bea.Id));
    }

    [Fact]
    public async Task UpgradeRecipeFieldsAsync_BackfillsCanonicalUnitsAndNormalizesExistingRecipeLines()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using (var command = connection.CreateCommand())
        {
            command.CommandText = $"""
                CREATE TABLE "Receta" ("id" INTEGER PRIMARY KEY);
                CREATE TABLE "Paso" ("id" INTEGER PRIMARY KEY, "nombre" TEXT NOT NULL, "descripcion" TEXT NOT NULL);
                CREATE TABLE "LineaReceta" ("id" INTEGER PRIMARY KEY, "cantidadNecesaria" INTEGER NOT NULL, "IngredienteCatalogoId" INTEGER NOT NULL);
                CREATE TABLE "Ingrediente" ("id" INTEGER PRIMARY KEY, "nombre" TEXT NOT NULL, "tipo" INTEGER NOT NULL, "g_racion" REAL NULL);
                CREATE TABLE "Usuario" ("id" INTEGER PRIMARY KEY);
                INSERT INTO "Ingrediente" ("id", "nombre", "tipo", "g_racion") VALUES
                    (1, 'Leche Entera', {(int)TipoIngrediente.leche_y_productos_lacteos}, 200),
                    (2, 'Huevo', {(int)TipoIngrediente.carne_y_productos_carnicos}, 60),
                    (3, 'Manzana Fuji', {(int)TipoIngrediente.frutas_y_productos_a_base_de_fruta}, 180),
                    (4, 'Arroz Redondo', {(int)TipoIngrediente.cereales_y_productos_a_base_de_cereales}, 80);
                INSERT INTO "LineaReceta" ("id", "cantidadNecesaria", "IngredienteCatalogoId") VALUES
                    (1, 200, 1),
                    (2, 120, 2),
                    (3, 180, 3),
                    (4, 160, 4);
                """;
            await command.ExecuteNonQueryAsync();
        }

        var options = new DbContextOptionsBuilder<EdibleDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new EdibleDbContext(options);

        await EdibleSchemaUpgrade.UpgradeRecipeFieldsAsync(context);
        await EdibleSchemaUpgrade.UpgradeRecipeFieldsAsync(context);

        await using var readCommand = connection.CreateCommand();
        readCommand.CommandText = "SELECT \"nombre\", \"unidadMedida\" FROM \"Ingrediente\" ORDER BY \"id\";";
        var units = new Dictionary<string, string>(StringComparer.Ordinal);
        await using (var reader = await readCommand.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
                units[reader.GetString(0)] = reader.GetString(1);
        }
        Assert.Equal("ml", units["Leche Entera"]);
        Assert.Equal("ud", units["Huevo"]);
        Assert.Equal("ud", units["Manzana Fuji"]);
        Assert.Equal("g", units["Arroz Redondo"]);

        await using var lineCommand = connection.CreateCommand();
        lineCommand.CommandText = "SELECT \"cantidadNecesaria\", \"unidadMedida\" FROM \"LineaReceta\" WHERE \"id\" = 2;";
        await using var lineReader = await lineCommand.ExecuteReaderAsync();
        Assert.True(await lineReader.ReadAsync());
        Assert.Equal(2, lineReader.GetInt32(0));
        Assert.Equal("ud", lineReader.GetString(1));
    }

    private static async Task<HashSet<string>> ReadColumnsAsync(SqliteConnection connection, string table)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = $"PRAGMA table_info(\"{table}\");";
        await using var reader = await command.ExecuteReaderAsync();
        var columns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        while (await reader.ReadAsync()) columns.Add(reader.GetString(1));
        return columns;
    }
}

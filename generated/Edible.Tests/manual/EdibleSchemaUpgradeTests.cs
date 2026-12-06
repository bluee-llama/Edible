using Edible.Infrastructure.Data;
using System.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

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
        foreach (var table in new[] { "Receta", "Paso", "LineaReceta" })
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
        Assert.NotEmpty(await ReadColumnsAsync(connection, "RecetaGuardada"));
        Assert.NotEmpty(await ReadColumnsAsync(connection, "ComentarioMeGusta"));

        await using var orderCommand = connection.CreateCommand();
        orderCommand.CommandText = "SELECT \"orden\" FROM \"Paso\" WHERE \"id\" = 7;";
        Assert.Equal(7L, (long)(await orderCommand.ExecuteScalarAsync())!);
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

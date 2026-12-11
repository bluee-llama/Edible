using System.Data.Common;
using Microsoft.EntityFrameworkCore;

namespace Edible.Infrastructure.Data;

public static class EdibleSchemaUpgrade
{
    public static async Task UpgradeRecipeFieldsAsync(EdibleDbContext context, CancellationToken cancellationToken = default)
    {
        await context.Database.OpenConnectionAsync(cancellationToken);
        try
        {
            var connection = context.Database.GetDbConnection();
            var recipeColumns = await ReadColumnsAsync(connection, "Receta", cancellationToken);
            if (recipeColumns.Count == 0)
                throw new InvalidOperationException("The Receta table is missing; initialize the Edible database before starting the web app.");

            var stepColumns = await ReadColumnsAsync(connection, "Paso", cancellationToken);
            if (stepColumns.Count == 0)
                throw new InvalidOperationException("The Paso table is missing; initialize the Edible database before starting the web app.");

            var lineColumns = await ReadColumnsAsync(connection, "LineaReceta", cancellationToken);
            if (lineColumns.Count == 0)
                throw new InvalidOperationException("The LineaReceta table is missing; initialize the Edible database before starting the web app.");

            var userColumns = await ReadColumnsAsync(connection, "Usuario", cancellationToken);
            if (userColumns.Count == 0)
                throw new InvalidOperationException("The Usuario table is missing; initialize the Edible database before starting the web app.");

            await AddColumnIfMissingAsync(connection, "Receta", recipeColumns, "raciones", "INTEGER NOT NULL DEFAULT 4", cancellationToken);
            await AddColumnIfMissingAsync(connection, "Receta", recipeColumns, "foto1", "TEXT NULL", cancellationToken);
            await AddColumnIfMissingAsync(connection, "Receta", recipeColumns, "foto2", "TEXT NULL", cancellationToken);
            await AddColumnIfMissingAsync(connection, "Receta", recipeColumns, "foto3", "TEXT NULL", cancellationToken);
            var addedOrder = await AddColumnIfMissingAsync(connection, "Paso", stepColumns, "orden", "INTEGER NOT NULL DEFAULT 0", cancellationToken);
            await AddColumnIfMissingAsync(connection, "Paso", stepColumns, "imagen", "TEXT NULL", cancellationToken);
            await AddColumnIfMissingAsync(connection, "LineaReceta", lineColumns, "unidadMedida", "TEXT NOT NULL DEFAULT 'g'", cancellationToken);
            await AddColumnIfMissingAsync(connection, "Usuario", userColumns, "email", "TEXT NULL", cancellationToken);
            await CreateEmailIndexIfMissingAsync(connection, cancellationToken);

            if (addedOrder)
            {
                await using var command = connection.CreateCommand();
                command.CommandText = "UPDATE \"Paso\" SET \"orden\" = \"id\" WHERE \"orden\" = 0;";
                await command.ExecuteNonQueryAsync(cancellationToken);
            }

            await CreateTableIfMissingAsync(connection,
                """
                CREATE TABLE "RecetaGuardada" (
                    "UsuarioId" INTEGER NOT NULL,
                    "RecetaId" INTEGER NOT NULL,
                    PRIMARY KEY ("UsuarioId", "RecetaId"),
                    FOREIGN KEY ("UsuarioId") REFERENCES "Usuario" ("id") ON DELETE CASCADE,
                    FOREIGN KEY ("RecetaId") REFERENCES "Receta" ("id") ON DELETE CASCADE
                );
                """,
                "RecetaGuardada", cancellationToken);
            await CreateTableIfMissingAsync(connection,
                """
                CREATE TABLE "ComentarioMeGusta" (
                    "UsuarioId" INTEGER NOT NULL,
                    "ComentarioId" INTEGER NOT NULL,
                    PRIMARY KEY ("UsuarioId", "ComentarioId"),
                    FOREIGN KEY ("UsuarioId") REFERENCES "Usuario" ("id") ON DELETE CASCADE,
                    FOREIGN KEY ("ComentarioId") REFERENCES "Comentario" ("id") ON DELETE CASCADE
                );
                """,
                "ComentarioMeGusta", cancellationToken);
        }
        finally
        {
            await context.Database.CloseConnectionAsync();
        }
    }

    private static async Task CreateEmailIndexIfMissingAsync(DbConnection connection, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_Usuario_email\" ON \"Usuario\" (\"email\" COLLATE NOCASE);";
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static async Task<HashSet<string>> ReadColumnsAsync(DbConnection connection, string table, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = $"PRAGMA table_info(\"{table}\");";
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var columns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        while (await reader.ReadAsync(cancellationToken))
            columns.Add(reader.GetString(1));
        return columns;
    }

    private static async Task<bool> AddColumnIfMissingAsync(
        DbConnection connection,
        string table,
        HashSet<string> columns,
        string column,
        string definition,
        CancellationToken cancellationToken)
    {
        if (columns.Contains(column)) return false;

        await using var command = connection.CreateCommand();
        command.CommandText = $"ALTER TABLE \"{table}\" ADD COLUMN \"{column}\" {definition};";
        await command.ExecuteNonQueryAsync(cancellationToken);
        columns.Add(column);
        return true;
    }

    private static async Task CreateTableIfMissingAsync(
        DbConnection connection,
        string createTableSql,
        string table,
        CancellationToken cancellationToken)
    {
        var columns = await ReadColumnsAsync(connection, table, cancellationToken);
        if (columns.Count > 0) return;

        await using var command = connection.CreateCommand();
        command.CommandText = createTableSql;
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}

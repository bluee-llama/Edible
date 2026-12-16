using System.Data.Common;
using Edible.Domain;
using Edible.Domain.Entities;
using Edible.Domain.Enums;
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

            var ingredientColumns = await ReadColumnsAsync(connection, "Ingrediente", cancellationToken);
            if (ingredientColumns.Count == 0)
                throw new InvalidOperationException("The Ingrediente table is missing; initialize the Edible database before starting the web app.");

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
            var addedIngredientUnit = await AddColumnIfMissingAsync(connection, "Ingrediente", ingredientColumns, "unidadMedida", "TEXT NOT NULL DEFAULT 'g'", cancellationToken);
            await AddColumnIfMissingAsync(connection, "Usuario", userColumns, "email", "TEXT NULL", cancellationToken);
            await AddColumnIfMissingAsync(connection, "Usuario", userColumns, "descripcion", "TEXT NOT NULL DEFAULT ''", cancellationToken);
            await AddColumnIfMissingAsync(connection, "Usuario", userColumns, "fotoPerfil", "TEXT NULL", cancellationToken);
            await AddColumnIfMissingAsync(connection, "Usuario", userColumns, "alergenosPerfil", "TEXT NOT NULL DEFAULT '[]'", cancellationToken);
            await AddColumnIfMissingAsync(connection, "Usuario", userColumns, "nameKey", "TEXT NOT NULL DEFAULT ''", cancellationToken);
            await CreateEmailIndexIfMissingAsync(connection, cancellationToken);
            await BackfillMissingUserEmailsAsync(connection, userColumns.Contains("name"), cancellationToken);
            await BackfillMissingUserNameKeysAsync(connection, userColumns.Contains("name"), cancellationToken);
            await CreateUserNameIndexIfMissingAsync(connection, cancellationToken);

            if (addedIngredientUnit)
            {
                await BackfillIngredientUnitsAsync(connection, ingredientColumns, cancellationToken);
                await NormalizeRecipeLineUnitsAsync(connection, lineColumns, ingredientColumns, cancellationToken);
            }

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
            await CreateTableIfMissingAsync(connection,
                """
                CREATE TABLE "UsuarioSeguimiento" (
                    "SeguidorId" INTEGER NOT NULL,
                    "SeguidoId" INTEGER NOT NULL,
                    PRIMARY KEY ("SeguidorId", "SeguidoId"),
                    CHECK ("SeguidorId" <> "SeguidoId"),
                    FOREIGN KEY ("SeguidorId") REFERENCES "Usuario" ("id") ON DELETE CASCADE,
                    FOREIGN KEY ("SeguidoId") REFERENCES "Usuario" ("id") ON DELETE CASCADE
                );
                """,
                "UsuarioSeguimiento", cancellationToken);
            await CreateUserFollowedIndexIfMissingAsync(connection, cancellationToken);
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

    private static async Task BackfillMissingUserNameKeysAsync(
        DbConnection connection,
        bool hasNameColumn,
        CancellationToken cancellationToken)
    {
        var users = new List<(long Id, string Name, string NameKey)>();
        await using (var readCommand = connection.CreateCommand())
        {
            readCommand.CommandText = hasNameColumn
                ? "SELECT \"id\", COALESCE(\"name\", ''), COALESCE(\"nameKey\", '') FROM \"Usuario\" ORDER BY \"id\";"
                : "SELECT \"id\", '', COALESCE(\"nameKey\", '') FROM \"Usuario\" ORDER BY \"id\";";
            await using var reader = await readCommand.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
                users.Add((reader.GetInt64(0), reader.GetString(1), reader.GetString(2)));
        }

        var usedKeys = users
            .Where(user => !string.IsNullOrWhiteSpace(user.NameKey))
            .Select(user => user.NameKey)
            .ToHashSet(StringComparer.Ordinal);

        foreach (var user in users.Where(user => string.IsNullOrWhiteSpace(user.NameKey)))
        {
            var nameKey = Usuario.NormalizeName(user.Name);
            if (string.IsNullOrWhiteSpace(nameKey))
                nameKey = $"LEGACY-{user.Id}";
            if (!usedKeys.Add(nameKey))
            {
                nameKey = $"{nameKey}\u0001{user.Id}";
                while (!usedKeys.Add(nameKey))
                    nameKey += "_";
            }

            await using var updateCommand = connection.CreateCommand();
            updateCommand.CommandText = "UPDATE \"Usuario\" SET \"nameKey\" = @nameKey WHERE \"id\" = @id;";
            var nameKeyParameter = updateCommand.CreateParameter();
            nameKeyParameter.ParameterName = "@nameKey";
            nameKeyParameter.Value = nameKey;
            updateCommand.Parameters.Add(nameKeyParameter);
            var idParameter = updateCommand.CreateParameter();
            idParameter.ParameterName = "@id";
            idParameter.Value = user.Id;
            updateCommand.Parameters.Add(idParameter);
            await updateCommand.ExecuteNonQueryAsync(cancellationToken);
        }
    }

    private static async Task CreateUserNameIndexIfMissingAsync(DbConnection connection, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_Usuario_nameKey\" ON \"Usuario\" (\"nameKey\");";
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static async Task CreateUserFollowedIndexIfMissingAsync(DbConnection connection, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "CREATE INDEX IF NOT EXISTS \"IX_UsuarioSeguimiento_SeguidoId\" ON \"UsuarioSeguimiento\" (\"SeguidoId\");";
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static async Task BackfillMissingUserEmailsAsync(DbConnection connection, bool hasNameColumn, CancellationToken cancellationToken)
    {
        var existingEmails = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        await using (var existingCmd = connection.CreateCommand())
        {
            existingCmd.CommandText = "SELECT \"email\" FROM \"Usuario\" WHERE \"email\" IS NOT NULL AND TRIM(\"email\") <> '';";
            await using var reader = await existingCmd.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                if (!reader.IsDBNull(0))
                    existingEmails.Add(reader.GetString(0).Trim());
            }
        }

        var missingUsers = new List<(long Id, string Name)>();
        await using (var missingCmd = connection.CreateCommand())
        {
            missingCmd.CommandText = hasNameColumn
                ? "SELECT \"id\", COALESCE(\"name\", '') FROM \"Usuario\" WHERE \"email\" IS NULL OR TRIM(\"email\") = '' ORDER BY \"id\";"
                : "SELECT \"id\", '' FROM \"Usuario\" WHERE \"email\" IS NULL OR TRIM(\"email\") = '' ORDER BY \"id\";";
            await using var reader = await missingCmd.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                missingUsers.Add((reader.GetInt64(0), reader.IsDBNull(1) ? string.Empty : reader.GetString(1)));
            }
        }

        if (missingUsers.Count == 0) return;

        foreach (var (id, name) in missingUsers)
        {
            var localPart = BuildDefaultEmailLocalPart(name, id);
            var candidate = $"{localPart}@edible.com";
            var suffix = 2;
            while (!existingEmails.Add(candidate))
            {
                candidate = $"{localPart}{suffix}@edible.com";
                suffix++;
            }

            await using var updateCmd = connection.CreateCommand();
            updateCmd.CommandText = "UPDATE \"Usuario\" SET \"email\" = @email WHERE \"id\" = @id;";
            var emailParam = updateCmd.CreateParameter();
            emailParam.ParameterName = "@email";
            emailParam.Value = candidate;
            updateCmd.Parameters.Add(emailParam);

            var idParam = updateCmd.CreateParameter();
            idParam.ParameterName = "@id";
            idParam.Value = id;
            updateCmd.Parameters.Add(idParam);

            await updateCmd.ExecuteNonQueryAsync(cancellationToken);
        }
    }

    private static async Task BackfillIngredientUnitsAsync(
        DbConnection connection,
        HashSet<string> ingredientColumns,
        CancellationToken cancellationToken)
    {
        var tipoColumn = ingredientColumns.Contains("tipo") ? "\"tipo\"" : "NULL";
        var ingredientes = new List<(long Id, string Nombre, TipoIngrediente? Tipo)>();

        await using (var readCommand = connection.CreateCommand())
        {
            readCommand.CommandText = $"SELECT \"id\", \"nombre\", {tipoColumn} FROM \"Ingrediente\";";
            await using var reader = await readCommand.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                TipoIngrediente? tipo = null;
                if (!reader.IsDBNull(2))
                {
                    var rawTipo = Convert.ToInt32(reader.GetValue(2), System.Globalization.CultureInfo.InvariantCulture);
                    if (Enum.IsDefined(typeof(TipoIngrediente), rawTipo))
                        tipo = (TipoIngrediente)rawTipo;
                }
                ingredientes.Add((reader.GetInt64(0), reader.IsDBNull(1) ? string.Empty : reader.GetString(1), tipo));
            }
        }

        foreach (var (id, nombre, tipo) in ingredientes)
        {
            await using var updateCommand = connection.CreateCommand();
            updateCommand.CommandText = "UPDATE \"Ingrediente\" SET \"unidadMedida\" = @unidad WHERE \"id\" = @id;";
            var unitParameter = updateCommand.CreateParameter();
            unitParameter.ParameterName = "@unidad";
            unitParameter.Value = UnidadMedidaIngrediente.Inferir(nombre, tipo);
            updateCommand.Parameters.Add(unitParameter);
            var idParameter = updateCommand.CreateParameter();
            idParameter.ParameterName = "@id";
            idParameter.Value = id;
            updateCommand.Parameters.Add(idParameter);
            await updateCommand.ExecuteNonQueryAsync(cancellationToken);
        }
    }

    private static async Task NormalizeRecipeLineUnitsAsync(
        DbConnection connection,
        HashSet<string> lineColumns,
        HashSet<string> ingredientColumns,
        CancellationToken cancellationToken)
    {
        if (!lineColumns.Contains("IngredienteCatalogoId") || !lineColumns.Contains("cantidadNecesaria"))
            return;

        var rationColumn = ingredientColumns.Contains("g_racion") ? "ingredient.\"g_racion\"" : "NULL";
        var lines = new List<(long Id, int Quantity, string OldUnit, string NewUnit, float? GramsPerUnit)>();
        await using (var readCommand = connection.CreateCommand())
        {
            readCommand.CommandText = $"""
                SELECT line."id", line."cantidadNecesaria", line."unidadMedida",
                       ingredient."unidadMedida", {rationColumn}
                FROM "LineaReceta" AS line
                INNER JOIN "Ingrediente" AS ingredient
                    ON ingredient."id" = line."IngredienteCatalogoId";
                """;
            await using var reader = await readCommand.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                var gramsPerUnit = reader.IsDBNull(4)
                    ? (float?)null
                    : Convert.ToSingle(reader.GetValue(4), System.Globalization.CultureInfo.InvariantCulture);
                lines.Add((
                    reader.GetInt64(0),
                    Convert.ToInt32(reader.GetValue(1), System.Globalization.CultureInfo.InvariantCulture),
                    reader.IsDBNull(2) ? UnidadMedidaIngrediente.Gramos : reader.GetString(2),
                    reader.IsDBNull(3) ? UnidadMedidaIngrediente.Gramos : reader.GetString(3),
                    gramsPerUnit));
            }
        }

        foreach (var (id, quantity, oldUnit, newUnit, gramsPerUnit) in lines)
        {
            if (oldUnit == newUnit) continue;

            var normalizedQuantity = UnidadMedidaIngrediente.ConvertirCantidad(quantity, oldUnit, newUnit, gramsPerUnit);
            await using var updateCommand = connection.CreateCommand();
            updateCommand.CommandText = """
                UPDATE "LineaReceta"
                SET "cantidadNecesaria" = @cantidad, "unidadMedida" = @unidad
                WHERE "id" = @id;
                """;
            var quantityParameter = updateCommand.CreateParameter();
            quantityParameter.ParameterName = "@cantidad";
            quantityParameter.Value = normalizedQuantity;
            updateCommand.Parameters.Add(quantityParameter);
            var unitParameter = updateCommand.CreateParameter();
            unitParameter.ParameterName = "@unidad";
            unitParameter.Value = newUnit;
            updateCommand.Parameters.Add(unitParameter);
            var idParameter = updateCommand.CreateParameter();
            idParameter.ParameterName = "@id";
            idParameter.Value = id;
            updateCommand.Parameters.Add(idParameter);
            await updateCommand.ExecuteNonQueryAsync(cancellationToken);
        }
    }

    private static string BuildDefaultEmailLocalPart(string name, long id)
    {
        var trimmed = name.Trim();
        if (string.Equals(trimmed, "Sample Usuario Name", StringComparison.OrdinalIgnoreCase)) return "sample.usuario";
        if (string.Equals(trimmed, "Sample Chef Name", StringComparison.OrdinalIgnoreCase)) return "sample.chef";

        var chars = trimmed
            .ToLowerInvariant()
            .Select(ch => (ch >= 'a' && ch <= 'z') || (ch >= '0' && ch <= '9') || ch == '_' || ch == '.' || ch == '-' ? ch : '.')
            .ToArray();
        var cleaned = new string(chars);
        while (cleaned.Contains("..", StringComparison.Ordinal))
            cleaned = cleaned.Replace("..", ".", StringComparison.Ordinal);
        cleaned = cleaned.Trim('.');
        return string.IsNullOrEmpty(cleaned) ? $"usuario{id}" : cleaned;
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

using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;
using Edible.Application.Abstractions;
using Edible.Domain.Entities;
using Edible.Domain.Enums;
using Edible.Domain.ValueObjects;
using Edible.Infrastructure.Data;
using Edible.Infrastructure.Exceptions;

namespace Edible.Infrastructure.Repositories;

public sealed class ChefRepository : RepositoryBase<Chef>, IChefRepository
{
    public ChefRepository(ILogger<ChefRepository>? logger = null)
        : base(logger)
    {
    }

    public ChefRepository(EdibleDbContext dbContext, ILogger<ChefRepository>? logger = null)
        : base(dbContext, logger)
    {
    }

    public async Task<IReadOnlyList<Chef>> ReadAllAsync()
    {
        try
        {
            return await DbContext.Set<Chef>().Include(entity => entity.Nevera).Include(entity => entity.ListaCompra).ToListAsync();
        }
        catch (Exception ex)
        {
            Logger?.LogError(ex, "Error reading all {Entity} entities.", EntityName);
            throw new DataException($"Error reading all {EntityName} entities.", ex);
        }
    }

    public async Task<Chef?> ReadAsync(object id)
    {
        try
        {
            var entity = await DbContext.Set<Chef>().FindAsync([id]);
                if (entity is not null) await DbContext.Entry(entity).Reference(item => item.Nevera).LoadAsync();
                if (entity is not null) await DbContext.Entry(entity).Reference(item => item.ListaCompra).LoadAsync();
            return entity;
        }
        catch (Exception ex)
        {
            Logger?.LogError(ex, "Error reading {Entity} entity with id {EntityId}.", EntityName, id);
            throw new DataException($"Error reading {EntityName} entity.", ex);
        }
    }

    public async Task SaveAsync(Chef entity)
    {
        var normalizedName = Usuario.NormalizeName(entity.Name);
        if (!entity.NameKey.StartsWith(normalizedName + "\u0001", StringComparison.Ordinal))
            entity.NameKey = normalizedName;

        await ExecuteRepositoryOperationInTransactionAsync(
            "Save",
            async dbContext =>
            {
                var set = dbContext.Set<Chef>();
                var entry = dbContext.Entry(entity);
                if (entry.State == EntityState.Detached)
                {
                    if (HasDefaultKey(entity))
                    {
                        set.Add(entity);
                    }
                    else
                    {
                        var exists = await EntityExistsAsync(set, entity);
                        if (exists)
                        {
                            set.Update(entity);
                        }
                        else
                        {
                            set.Add(entity);
                        }
                    }
                }
                else
                {
                    set.Update(entity);
                }
            },
            $"Error saving {EntityName} entity.");
    }

    public async Task DeleteAsync(Chef entity)
    {
        await ExecuteRepositoryOperationInTransactionAsync(
            "Delete",
            async dbContext =>
            {
                var recetaIds = await dbContext.Set<Receta>()
                    .Where(receta => receta.Chef.Id == entity.Id)
                    .Select(receta => receta.Id)
                    .ToListAsync();
                if (recetaIds.Count > 0)
                {
                    var ingredientesVinculados = await dbContext.Set<IngredienteNevera>()
                        .Where(item => item.Receta != null && recetaIds.Contains(item.Receta.Id))
                        .ToListAsync();
                    if (ingredientesVinculados.Count > 0)
                    {
                        foreach (var item in ingredientesVinculados)
                        {
                            item.Receta = null!;
                        }
                        await dbContext.SaveChangesAsync();
                    }
                }

                dbContext.Set<Chef>().Remove(entity);
            },
            $"Error deleting {EntityName} entity.");
    }

    public async Task SetUsuarioChefStatusAsync(int usuarioId, bool esChef)
    {
        if (usuarioId <= 0) throw new ArgumentOutOfRangeException(nameof(usuarioId));

        var usuarioExiste = await DbContext.Set<Usuario>().AnyAsync(usuario => usuario.Id == usuarioId);
        if (!usuarioExiste) throw new InvalidOperationException("No se encontró el usuario.");

        var yaEsChef = await DbContext.Set<Chef>().AnyAsync(chef => chef.Id == usuarioId);
        if (yaEsChef == esChef) return;

        if (esChef)
        {
            await DbContext.Database.ExecuteSqlInterpolatedAsync(
                $"INSERT INTO \"Chef\" (\"id\") VALUES ({usuarioId})");
            return;
        }

        var tieneRecetas = await DbContext.Set<Receta>()
            .AnyAsync(receta => receta.Chef.Id == usuarioId);
        if (tieneRecetas)
            throw new InvalidOperationException("No puedes dejar de ser chef mientras tengas recetas publicadas. Retíralas primero.");

        await DbContext.Database.ExecuteSqlInterpolatedAsync(
            $"DELETE FROM \"Chef\" WHERE \"id\" = {usuarioId}");
    }

    private static bool HasDefaultKey(Chef entity) => false;

    private static Task<bool> EntityExistsAsync(DbSet<Chef> set, Chef entity) =>
        Task.FromResult(true);

}
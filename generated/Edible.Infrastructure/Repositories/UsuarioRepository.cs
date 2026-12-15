using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;
using Edible.Application.Abstractions;
using Edible.Domain.Entities;
using Edible.Domain.Enums;
using Edible.Domain.ValueObjects;
using Edible.Infrastructure.Data;
using Edible.Infrastructure.Exceptions;

namespace Edible.Infrastructure.Repositories;

public sealed class UsuarioRepository : RepositoryBase<Usuario>, IUsuarioRepository
{
    public UsuarioRepository(ILogger<UsuarioRepository>? logger = null)
        : base(logger)
    {
    }

    public UsuarioRepository(EdibleDbContext dbContext, ILogger<UsuarioRepository>? logger = null)
        : base(dbContext, logger)
    {
    }

    public async Task<IReadOnlyList<Usuario>> ReadAllAsync()
    {
        try
        {
            return await DbContext.Set<Usuario>().Include(entity => entity.Nevera).Include(entity => entity.ListaCompra).ToListAsync();
        }
        catch (Exception ex)
        {
            Logger?.LogError(ex, "Error reading all {Entity} entities.", EntityName);
            throw new DataException($"Error reading all {EntityName} entities.", ex);
        }
    }

    public async Task<Usuario?> ReadAsync(object id)
    {
        try
        {
            var entity = await DbContext.Set<Usuario>().FindAsync([id]);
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

    public async Task<Usuario?> ReadByEmailAsync(string email)
    {
        try
        {
            var normalizedEmail = email.Trim();
            return await DbContext.Set<Usuario>()
                .Include(entity => entity.Nevera)
                .Include(entity => entity.ListaCompra)
                .FirstOrDefaultAsync(entity => entity.Email != null && entity.Email == normalizedEmail);
        }
        catch (Exception ex)
        {
            Logger?.LogError(ex, "Error reading {Entity} entity by email.", EntityName);
            throw new DataException($"Error reading {EntityName} entity by email.", ex);
        }
    }

    public async Task SaveAsync(Usuario entity)
    {
        await ExecuteRepositoryOperationInTransactionAsync(
            "Save",
            async dbContext =>
            {
                var set = dbContext.Set<Usuario>();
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

    public async Task DeleteAsync(Usuario entity)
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

                dbContext.Set<Usuario>().Remove(entity);
            },
            $"Error deleting {EntityName} entity.");
    }

    private static bool HasDefaultKey(Usuario entity) =>
        EqualityComparer<int>.Default.Equals(entity.Id, default);

    private static Task<bool> EntityExistsAsync(DbSet<Usuario> set, Usuario entity) =>
        set.AsNoTracking().AnyAsync(existing => existing.Id == entity.Id);

}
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
        var normalizedName = Usuario.NormalizeName(entity.Name);
        if (!entity.NameKey.StartsWith(normalizedName + "\u0001", StringComparison.Ordinal))
            entity.NameKey = normalizedName;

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

    public async Task<bool> NameExistsAsync(string name, int? excludingId = null)
    {
        var normalizedName = Usuario.NormalizeName(name);
        var names = await DbContext.Set<Usuario>()
            .AsNoTracking()
            .Where(user => excludingId == null || user.Id != excludingId)
            .Select(user => user.Name)
            .ToListAsync();

        return names.Any(existingName =>
            string.Equals(Usuario.NormalizeName(existingName), normalizedName, StringComparison.Ordinal));
    }

    public async Task<IReadOnlyList<Usuario>> SearchProfilesAsync(string name)
    {
        var normalizedName = Usuario.NormalizeName(name);
        if (normalizedName.Length < 2) return [];

        try
        {
            return await DbContext.Set<Usuario>()
                .AsNoTracking()
                .Where(user => user.NameKey.StartsWith(normalizedName))
                .OrderBy(user => user.Name)
                .Take(30)
                .ToListAsync();
        }
        catch (Exception ex)
        {
            Logger?.LogError(ex, "Error searching public profiles.");
            throw new DataException("Error searching public profiles.", ex);
        }
    }

    public async Task<(int Followers, int Following)> ReadFollowCountsAsync(int userId)
    {
        var counts = await DbContext.Set<Usuario>()
            .Where(user => user.Id == userId)
            .Select(user => new
            {
                Followers = user.Seguidores.Count,
                Following = user.Seguidos.Count
            })
            .SingleOrDefaultAsync();
        return counts is null ? (0, 0) : (counts.Followers, counts.Following);
    }

    public async Task<IReadOnlyList<Usuario>> ReadFollowersAsync(int userId) =>
        await DbContext.Set<Usuario>()
            .Where(user => user.Id == userId)
            .SelectMany(user => user.Seguidores)
            .OrderBy(user => user.Name)
            .ToListAsync();

    public async Task<IReadOnlyList<Usuario>> ReadFollowingAsync(int userId) =>
        await DbContext.Set<Usuario>()
            .Where(user => user.Id == userId)
            .SelectMany(user => user.Seguidos)
            .OrderBy(user => user.Name)
            .ToListAsync();

    public Task<bool> IsFollowingAsync(int followerId, int followedId) =>
        DbContext.Set<Usuario>()
            .Where(user => user.Id == followerId)
            .SelectMany(user => user.Seguidos)
            .AnyAsync(user => user.Id == followedId);

    public Task FollowAsync(int followerId, int followedId) =>
        ExecuteRepositoryOperationInTransactionAsync(
            "Follow",
            async dbContext =>
            {
                if (followerId == followedId)
                    throw new InvalidOperationException("No puedes seguirte a ti mismo.");

                var follower = await dbContext.Set<Usuario>()
                    .Include(user => user.Seguidos)
                    .FirstOrDefaultAsync(user => user.Id == followerId)
                    ?? throw new KeyNotFoundException("No se encontró el usuario que quiere seguir.");
                var followed = await dbContext.Set<Usuario>().FindAsync(followedId)
                    ?? throw new KeyNotFoundException("No se encontró el perfil que se quiere seguir.");

                if (!followed.Publico)
                    throw new InvalidOperationException("No se puede seguir un perfil privado.");
                if (!follower.Seguidos.Any(user => user.Id == followedId))
                    follower.Seguidos.Add(followed);
            },
            "Error following a user.");

    public Task UnfollowAsync(int followerId, int followedId) =>
        ExecuteRepositoryOperationInTransactionAsync(
            "Unfollow",
            async dbContext =>
            {
                var follower = await dbContext.Set<Usuario>()
                    .Include(user => user.Seguidos)
                    .FirstOrDefaultAsync(user => user.Id == followerId)
                    ?? throw new KeyNotFoundException("No se encontró el usuario que quiere dejar de seguir.");
                var followed = follower.Seguidos.FirstOrDefault(user => user.Id == followedId);
                if (followed is not null)
                    follower.Seguidos.Remove(followed);
            },
            "Error unfollowing a user.");

    public Task RemoveFollowersAsync(int userId) =>
        ExecuteRepositoryOperationInTransactionAsync(
            "RemoveFollowers",
            async dbContext =>
            {
                var user = await dbContext.Set<Usuario>()
                    .Include(entity => entity.Seguidores)
                    .FirstOrDefaultAsync(entity => entity.Id == userId)
                    ?? throw new KeyNotFoundException("No se encontró el usuario.");
                user.Seguidores.Clear();
            },
            "Error removing followers from a private user.");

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
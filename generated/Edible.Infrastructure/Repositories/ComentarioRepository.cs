using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;
using Edible.Application.Abstractions;
using Edible.Domain.Entities;
using Edible.Domain.Enums;
using Edible.Domain.ValueObjects;
using Edible.Infrastructure.Data;
using Edible.Infrastructure.Exceptions;

namespace Edible.Infrastructure.Repositories;

public sealed class ComentarioRepository : RepositoryBase<Comentario>, IComentarioRepository
{
    public ComentarioRepository(ILogger<ComentarioRepository>? logger = null)
        : base(logger)
    {
    }

    public ComentarioRepository(EdibleDbContext dbContext, ILogger<ComentarioRepository>? logger = null)
        : base(dbContext, logger)
    {
    }

    public async Task<IReadOnlyList<Comentario>> ReadAllAsync()
    {
        try
        {
            return await DbContext.Set<Comentario>()
                .Include(entity => entity.Comentador)
                .Include(entity => entity.Receta)
                .Include(entity => entity.UsuariosQueLesGusta)
                .ToListAsync();
        }
        catch (Exception ex)
        {
            Logger?.LogError(ex, "Error reading all {Entity} entities.", EntityName);
            throw new DataException($"Error reading all {EntityName} entities.", ex);
        }
    }

    public async Task<Comentario?> ReadAsync(object id)
    {
        try
        {
            var entity = await DbContext.Set<Comentario>().FindAsync([id]);
                if (entity is not null) await DbContext.Entry(entity).Reference(item => item.Comentador).LoadAsync();
                if (entity is not null) await DbContext.Entry(entity).Reference(item => item.Receta).LoadAsync();
                if (entity is not null) await DbContext.Entry(entity).Collection(item => item.UsuariosQueLesGusta).LoadAsync();
            return entity;
        }
        catch (Exception ex)
        {
            Logger?.LogError(ex, "Error reading {Entity} entity with id {EntityId}.", EntityName, id);
            throw new DataException($"Error reading {EntityName} entity.", ex);
        }
    }

    public async Task SaveAsync(Comentario entity)
    {
        await ExecuteRepositoryOperationInTransactionAsync(
            "Save",
            async dbContext =>
            {
                var set = dbContext.Set<Comentario>();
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

    public async Task DeleteAsync(Comentario entity)
    {
        await ExecuteRepositoryOperationInTransactionAsync(
            "Delete",
            dbContext =>
            {
                dbContext.Set<Comentario>().Remove(entity);
                return Task.CompletedTask;
            },
            $"Error deleting {EntityName} entity.");
    }

    private static bool HasDefaultKey(Comentario entity) =>
        EqualityComparer<int>.Default.Equals(entity.Id, default);

    private static Task<bool> EntityExistsAsync(DbSet<Comentario> set, Comentario entity) =>
        set.AsNoTracking().AnyAsync(existing => existing.Id == entity.Id);

    public async Task<bool> ToggleMeGustaAsync(int comentarioId, int usuarioId)
    {
        var comentario = await DbContext.Set<Comentario>()
            .Include(item => item.UsuariosQueLesGusta)
            .FirstOrDefaultAsync(item => item.Id == comentarioId)
            ?? throw new KeyNotFoundException("No se encontró el comentario.");
        var usuario = await DbContext.Set<Usuario>().FindAsync(usuarioId)
            ?? throw new KeyNotFoundException("No se encontró el usuario.");

        var leGusta = comentario.UsuariosQueLesGusta.Any(item => item.Id == usuarioId);
        if (leGusta)
            comentario.UsuariosQueLesGusta.Remove(usuario);
        else
            comentario.UsuariosQueLesGusta.Add(usuario);
        await SaveAsync(comentario);
        return !leGusta;
    }

}
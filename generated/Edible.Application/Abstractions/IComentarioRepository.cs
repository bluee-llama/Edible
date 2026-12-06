using Edible.Domain.Entities;

namespace Edible.Application.Abstractions;

public interface IComentarioRepository : IRepository<Comentario>
{
    Task<bool> ToggleMeGustaAsync(int comentarioId, int usuarioId);
}

using Edible.Domain.Entities;

namespace Edible.Application.Abstractions;

public interface IChefRepository : IRepository<Chef>
{
    Task SetUsuarioChefStatusAsync(int usuarioId, bool esChef);
}

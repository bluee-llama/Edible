using Edible.Domain.Entities;

namespace Edible.Application.Abstractions;

public interface IUsuarioRepository : IRepository<Usuario>
{
    Task<Usuario?> ReadByEmailAsync(string email);
}

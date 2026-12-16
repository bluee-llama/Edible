using Edible.Domain.Entities;

namespace Edible.Application.Abstractions;

public interface IUsuarioRepository : IRepository<Usuario>
{
    Task<Usuario?> ReadByEmailAsync(string email);
    Task<bool> NameExistsAsync(string name, int? excludingId = null);
    Task<IReadOnlyList<Usuario>> SearchProfilesAsync(string name);
    Task<(int Followers, int Following)> ReadFollowCountsAsync(int userId);
    Task<IReadOnlyList<Usuario>> ReadFollowersAsync(int userId);
    Task<IReadOnlyList<Usuario>> ReadFollowingAsync(int userId);
    Task<bool> IsFollowingAsync(int followerId, int followedId);
    Task FollowAsync(int followerId, int followedId);
    Task UnfollowAsync(int followerId, int followedId);
    Task RemoveFollowersAsync(int userId);
}

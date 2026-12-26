using NetGames.Domain.Players;

namespace NetGames.Application.Abstractions;

public interface IPlayerRepository
{
    Task<Player?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<Player?> GetByUserIdAsync(string userId, CancellationToken ct = default);
    Task<IReadOnlyList<Player>> GetByIdsAsync(IEnumerable<Guid> ids, CancellationToken ct = default);
    void Add(Player player);
}
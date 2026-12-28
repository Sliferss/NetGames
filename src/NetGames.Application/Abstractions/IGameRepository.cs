using NetGames.Domain.Games;

namespace NetGames.Application.Abstractions;

public interface IGameRepository
{
    Task<Game?> GetBySlugAsync(string slug, CancellationToken ct = default);
    Task<IReadOnlyList<Game>> GetEnabledAsync(CancellationToken ct = default);
    Task<IReadOnlyList<Game>> GetAllAsync(CancellationToken ct = default);
    void Add(Game game);
}
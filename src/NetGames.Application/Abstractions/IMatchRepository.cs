using NetGames.Domain.Matches;

namespace NetGames.Application.Abstractions;

public interface IMatchRepository
{
    /// <summary>Loads the match including its participants.</summary>
    Task<Match?> GetByIdAsync(Guid id, CancellationToken ct = default);
    void Add(Match match);
}
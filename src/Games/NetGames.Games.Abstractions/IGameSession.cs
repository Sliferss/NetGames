using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace NetGames.Games.Abstractions;

/// <summary>Everything a game is allowed to ask of the platform.</summary>
public interface IGameSession
{
    string GameSlug { get; }

    /// <summary>The signed-in player who opened the game.</summary>
    GamePlayer Player { get; }

    /// <summary>Records the start of a match. With no playerIds it's a solo match for <see cref="Player"/>.</summary>
    Task<Guid> StartMatchAsync(IReadOnlyCollection<Guid>? playerIds = null, CancellationToken ct = default);

    /// <summary>Records each player's outcome. Wins, losses and draws appear on the leaderboards.</summary>
    Task CompleteMatchAsync(Guid matchId, IReadOnlyCollection<GameResult> results, CancellationToken ct = default);

    /// <summary>Ends a match without a result. Abandoned matches never count.</summary>
    Task AbandonMatchAsync(Guid matchId, CancellationToken ct = default);
}

public sealed record GamePlayer(Guid Id, string DisplayName);

public sealed record GameResult(Guid PlayerId, GameOutcome Outcome, int Score = 0);

public enum GameOutcome
{
    Win,
    Loss,
    Draw
}
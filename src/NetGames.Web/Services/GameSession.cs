using NetGames.Application.Matches;
using NetGames.Domain.Matches;
using NetGames.Games.Abstractions;

namespace NetGames.Web.Services;

/// <summary>
/// The platform's implementation of IGameSession: turns game calls into Application use cases.
/// Each call creates its own DI scope, so it gets a fresh DbContext. That matters here because an
/// interactive game component can stay open for a long time.
/// </summary>
public sealed class GameSession(string gameSlug, GamePlayer player, IServiceScopeFactory scopeFactory) : IGameSession
{
    public string GameSlug => gameSlug;
    public GamePlayer Player => player;

    public Task<Guid> StartMatchAsync(IReadOnlyCollection<Guid>? playerIds = null, CancellationToken ct = default) =>
        UseMatchService(matches => matches.StartMatchAsync(gameSlug, playerIds ?? new[] { player.Id }, ct));

    public Task CompleteMatchAsync(Guid matchId, IReadOnlyCollection<GameResult> results, CancellationToken ct = default) =>
        UseMatchService(async matches =>
        {
            var domainResults = results
                .Select(r => new ParticipantResult(r.PlayerId, ToDomain(r.Outcome), r.Score))
                .ToList();

            await matches.CompleteMatchAsync(matchId, domainResults, ct);
            return true;
        });

    public Task AbandonMatchAsync(Guid matchId, CancellationToken ct = default) =>
        UseMatchService(async matches =>
        {
            await matches.AbandonMatchAsync(matchId, ct);
            return true;
        });

    private async Task<T> UseMatchService<T>(Func<MatchService, Task<T>> action)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        return await action(scope.ServiceProvider.GetRequiredService<MatchService>());
    }

    private static MatchOutcome ToDomain(GameOutcome outcome) => outcome switch
    {
        GameOutcome.Win => MatchOutcome.Win,
        GameOutcome.Loss => MatchOutcome.Loss,
        GameOutcome.Draw => MatchOutcome.Draw,
        _ => throw new ArgumentOutOfRangeException(nameof(outcome))
    };
}
namespace NetGames.Application.Leaderboards;

public sealed record PlayerStats(Guid PlayerId, string DisplayName, int Wins, int Losses, int Draws)
{
    public int Played => Wins + Losses + Draws;
    public double WinRate => Played == 0 ? 0 : (double)Wins / Played;
}
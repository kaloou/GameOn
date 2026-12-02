using GameOn.Models;
using GameOn.Services;

namespace GameOn.Tests.Services;

public class ScoreServiceTests
{
    static readonly DateTime Day = new(2026, 12, 2, 8, 0, 0);

    // Partie commencée à startMinute, terminée durationMinutes plus tard
    static GameSession Session(int id, int startMinute, int durationMinutes) =>
        new(id, "", Day.AddMinutes(startMinute), Status.COMPLETED)
        {
            CompletedAt = Day.AddMinutes(startMinute + durationMinutes)
        };

    [Fact]
    public void Rank_GivesPointsToTheFourFastest_ByResolutionTime()
    {
        var sessions = new[]
        {
            Session(1, 0, 30),
            Session(2, 60, 5),   // commencée plus tard mais la plus rapide
            Session(3, 0, 12),
            Session(4, 10, 20),
            Session(5, 0, 8),
            Session(6, 0, 40),
        };

        var ranking = ScoreService.Rank(sessions);

        Assert.Equal(new[] { 2, 5, 3, 4, 1, 6 }, ranking.Select(r => r.Session.SessionId));
        Assert.Equal(new[] { 10, 6, 3, 1, 0, 0 }, ranking.Select(r => r.Points));
    }

    [Fact]
    public void Rank_SameTime_FirstFinishedWins()
    {
        var ranking = ScoreService.Rank(new[] { Session(1, 30, 10), Session(2, 0, 10) });

        Assert.Equal(new[] { 2, 1 }, ranking.Select(r => r.Session.SessionId));
    }
}

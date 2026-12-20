using GameOn.Services;

namespace GameOn.Tests.Services;

public class LeaderboardServiceTests
{
    static readonly DateTime Today = new(2026, 12, 20);

    static int Streak(params int[] daysAgo) =>
        LeaderboardService.Streak(daysAgo.Select(d => Today.AddDays(-d)), Today);

    [Fact]
    public void Streak_CountsConsecutiveDays_AndStopsAtTheFirstGap()
    {
        Assert.Equal(3, Streak(0, 1, 2, 4));
        Assert.Equal(2, Streak(1, 2));  // défi du jour pas encore fait : la série tient
        Assert.Equal(0, Streak(2, 3));  // hier manqué
        Assert.Equal(0, Streak());
    }
}

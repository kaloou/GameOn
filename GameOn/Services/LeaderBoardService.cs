using System.Globalization;
using GameOn.Data;
using GameOn.Models;
using Microsoft.EntityFrameworkCore;

namespace GameOn.Services
{
    // Une ligne de classement 
    public record PlayerRanking(int Rank, string Initials, string Name, string Department, int Points);


    // Lecture des classements à partir des GameScore 
    public class LeaderboardService
    {
        // Lundi de la semaine (ISO) qui contient cette date
        public static DateTime WeekStart(DateTime date)
            => ISOWeek.ToDateTime(ISOWeek.GetYear(date), ISOWeek.GetWeekOfYear(date), DayOfWeek.Monday);

        // Classement d'une semaine pour une difficulté : total des points par joueur
        public async Task<List<PlayerRanking>> GetWeekRankingAsync(DateTime weekStart, Difficulty difficulty, int count)
        {
            DateTime weekEnd = weekStart.AddDays(7);

            using var context = new AppDbContext();
            var rows = await context.GameScores
                .Where(s => s.Date >= weekStart && s.Date < weekEnd
                         && s.GameSession.DailyChallenge != null
                         && s.GameSession.DailyChallenge.Difficulty == difficulty)
                .GroupBy(s => new
                {
                    s.EmployeeId,
                    s.Employee.Firstname,
                    s.Employee.Lastname,
                    Department = s.Employee.Department.Name
                })
                .Select(g => new
                {
                    g.Key.Firstname,
                    g.Key.Lastname,
                    g.Key.Department,
                    Points = g.Sum(s => s.Points)
                })
                .OrderByDescending(r => r.Points)
                .ThenBy(r => r.Lastname)
                .Take(count)
                .ToListAsync();

            return rows
                .Select((r, i) => new PlayerRanking(
                    i + 1,
                    $"{r.Firstname[..1]}{r.Lastname[..1]}".ToUpper(),
                    $"{r.Firstname} {r.Lastname}",
                    r.Department,
                    r.Points))
                .ToList();
        }

        // Nombre de joueurs ayant commencé une partie aujourd'hui
        public async Task<int> CountPlayersTodayAsync(int gameId)
        {
            DateTime today = DateTime.Today;
            DateTime tomorrow = today.AddDays(1);

            using var context = new AppDbContext();
            return await context.GameSessions
                .Where(s => s.GameId == gameId && s.StartedAt >= today && s.StartedAt < tomorrow)
                .Select(s => s.EmployeeId)
                .Distinct()
                .CountAsync();
        }

        // Nombre de grilles terminées aujourd'hui
        public async Task<int> CountCompletedTodayAsync(int gameId)
        {
            DateTime today = DateTime.Today;
            DateTime tomorrow = today.AddDays(1);

            using var context = new AppDbContext();
            return await context.GameSessions
                .CountAsync(s => s.GameId == gameId
                              && s.StartedAt >= today && s.StartedAt < tomorrow
                              && s.Status == Status.COMPLETED);
        }
    }
}
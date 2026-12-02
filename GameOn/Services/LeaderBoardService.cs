using System.Globalization;
using GameOn.Data;
using GameOn.Models;
using Microsoft.EntityFrameworkCore;

namespace GameOn.Services
{
    // Infos de l'accueil (le classement lui-même vient de ScoreService)
    public class LeaderboardService
    {
        // Lundi de la semaine (ISO) qui contient cette date
        public static DateTime WeekStart(DateTime date)
            => ISOWeek.ToDateTime(ISOWeek.GetYear(date), ISOWeek.GetWeekOfYear(date), DayOfWeek.Monday);

        // Départements de la compagnie qui ont accès à ce jeu
        public async Task<List<string>> GetDepartmentNamesAsync(int companyId, int gameId)
        {
            using var context = new AppDbContext();
            return await context.Departments
                .Where(d => d.CompanyId == companyId && d.Games.Any(g => g.GameId == gameId))
                .OrderBy(d => d.Name)
                .Select(d => d.Name)
                .ToListAsync();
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
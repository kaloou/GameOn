using GameOn.Data;
using GameOn.Models;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace GameOn.Services
{
    // Score d'un joueur sur une période : points cumulés et meilleur temps
    public record PlayerScore(Employee Employee, int Points, TimeSpan BestTime);

    // Champion d'un département d'une compagnie : son total de points depuis le début
    public record Champion(string Firstname, string Lastname, string Department, string Company, int Points);

    // Points du sujet : 10 / 6 / 3 / 1 pour les 4 plus rapides de chaque défi du jour (classé, pas casual).
    // Chaque compagnie a sa propre compétition : le classement se fait entre employés d'une même compagnie.
    public class ScoreService
    {
        private static readonly int[] PointsByRank = { 10, 6, 3, 1 };

        // Classe les parties terminées d'un même défi (et d'une même compagnie) par temps de résolution
        // (égalité : la première terminée passe devant) et donne les points de chacune
        public static List<(GameSession Session, int Points)> Rank(IEnumerable<GameSession> sessions) =>
            sessions.OrderBy(s => s.CompletedAt!.Value - s.StartedAt)
                    .ThenBy(s => s.CompletedAt)
                    .Select((s, i) => (s, i < PointsByRank.Length ? PointsByRank[i] : 0))
                    .ToList();

        // Clôture des jours passés : enregistre les GameScore des défis terminés.
        // Appelée au lancement d'une partie et à l'ouverture du classement : le premier qui passe
        // après minuit fait le calcul, les suivants ne trouvent plus rien à faire.
        public async Task FinalizePastDaysAsync()
        {
            using var context = new AppDbContext();

            // 1. Les parties pas terminées avant minuit expirent (avant le calcul :
            //    une partie de la veille ne peut plus arriver après coup dans le classement)
            await context.GameSessions
                .Where(s => s.Status == Status.STARTED && s.DailyChallenge!.Date < DateTime.Today)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, Status.EXPIRED));

            // 2. Parties terminées des défis classés passés, dont le défi n'a encore aucun score
            List<GameSession> toScore = await context.GameSessions
                .Include(s => s.DailyChallenge)
                .Include(s => s.Employee).ThenInclude(e => e.Department)
                .Where(s => s.Status == Status.COMPLETED
                         && s.DailyChallenge!.Date < DateTime.Today
                         && (s.DailyChallenge.Difficulty == Difficulty.EASY
                          || s.DailyChallenge.Difficulty == Difficulty.MEDIUM
                          || s.DailyChallenge.Difficulty == Difficulty.HARD)
                         && !s.DailyChallenge.GameSessions.Any(o => o.GameScore != null))
                .ToListAsync();

            if (toScore.Count == 0) return;

            // Une ligne par partie terminée (0 point au-delà du 4e) : tous les résultats sont conservés
            foreach (var challengeSessions in toScore.GroupBy(s => (s.DailyChallengeId, s.Employee.Department.CompanyId)))
            {
                DateTime date = challengeSessions.First().DailyChallenge!.Date;

                foreach (var (session, points) in Rank(challengeSessions))
                {
                    context.GameScores.Add(new GameScore(0, ISOWeek.GetWeekOfYear(date), date, points)
                    {
                        EmployeeId = session.EmployeeId,
                        GameId = session.GameId,
                        GameSessionId = session.SessionId
                    });
                }
            }

            try
            {
                await context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                // Un autre joueur a fait le calcul en même temps : l'index unique sur GameSessionId
                // refuse les doublons, ses scores sont déjà en base
            }
        }

        // Hall of Fame : le joueur avec le plus de points (enregistrés, toutes difficultés, depuis le début)
        // dans chaque département de chaque compagnie, du plus grand total au plus petit
        public async Task<List<Champion>> GetHallOfFameAsync(int gameId)
        {
            using var context = new AppDbContext();

            var totals = await context.GameScores
                .Where(s => s.GameId == gameId)
                .GroupBy(s => new
                {
                    s.EmployeeId,
                    s.Employee.Firstname,
                    s.Employee.Lastname,
                    s.Employee.DepartmentId,
                    Department = s.Employee.Department.Name,
                    s.Employee.Department.CompanyId
                })
                .Select(g => new { g.Key, Points = g.Sum(s => s.Points) })
                .Where(t => t.Points > 0)
                .ToListAsync();

            // Department n'a pas de navigation vers Company en base : les noms sont lus à part
            Dictionary<int, string> companies = await context.Companies.ToDictionaryAsync(c => c.CompanyId, c => c.Name);

            // Égalité dans un département : départagée par le nom de famille
            return totals
                .GroupBy(t => t.Key.DepartmentId)
                .Select(d => d.OrderByDescending(t => t.Points).ThenBy(t => t.Key.Lastname).First())
                .OrderByDescending(t => t.Points)
                .Select(t => new Champion(t.Key.Firstname, t.Key.Lastname, t.Key.Department, companies[t.Key.CompanyId], t.Points))
                .ToList();
        }

        // Classement d'une compagnie pour un jeu et une difficulté entre deux dates (from null = depuis le début).
        // Seuls les points enregistrés dans GameScore comptent, sauf live = true (période "Today") :
        // les parties pas encore clôturées reçoivent alors des points provisoires calculés en direct.
        // ponytail: charge toutes les parties de la période en mémoire, suffisant pour une soixantaine d'employés ;
        // passer à un GroupBy SQL si "All time" devient lent
        public async Task<List<PlayerScore>> GetLeaderboardAsync(int companyId, int gameId, Difficulty difficulty, DateTime? from, DateTime to, bool live)
        {
            using var context = new AppDbContext();
            List<GameSession> sessions = await context.GameSessions
                .AsNoTracking()
                .Include(s => s.Employee).ThenInclude(e => e.Department)
                .Include(s => s.GameScore)
                .Where(s => s.GameId == gameId
                         && s.Employee.Department.CompanyId == companyId
                         && s.Status == Status.COMPLETED
                         && (live || s.GameScore != null)
                         && s.DailyChallenge!.Difficulty == difficulty
                         && (from == null || s.DailyChallenge.Date >= from)
                         && s.DailyChallenge.Date <= to)
                .ToListAsync();

            // Points provisoires pour les défis pas encore clôturés (ceux d'aujourd'hui)
            var livePoints = sessions.Where(s => s.GameScore == null)
                                     .GroupBy(s => s.DailyChallengeId)
                                     .SelectMany(Rank)
                                     .ToDictionary(r => r.Session.SessionId, r => r.Points);

            return sessions
                .GroupBy(s => s.EmployeeId)
                .Select(g => new PlayerScore(
                    g.First().Employee,
                    g.Sum(s => s.GameScore?.Points ?? livePoints[s.SessionId]),
                    g.Min(s => s.CompletedAt!.Value - s.StartedAt)))
                .OrderByDescending(p => p.Points)
                .ThenBy(p => p.BestTime)
                .ToList();
        }
    }
}

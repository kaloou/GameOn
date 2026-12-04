using GameOn.Data;
using GameOn.Models;
using Microsoft.EntityFrameworkCore;

namespace GameOn.Services
{
    // Un collègue qu'on peut défier (pour la liste déroulante)
    public class ColleagueOption
    {
        public int EmployeeId { get; }
        public string Label { get; }   // Julien Bouchard (Assurance qualité)

        public ColleagueOption(int employeeId, string label)
        {
            EmployeeId = employeeId;
            Label = label;
        }
    }

    // Un duel tel qu'il s'affiche sur l'accueil
    public class DuelInfo
    {
        public string Description { get; }  
        public string Status { get; }        // En attente, Gagné, Perdu, Expiré

        public DuelInfo(string description, string status)
        {
            Description = description;
            Status = status;
        }
    }

    public class DuelService
    {
        // Collègues de la même compagnie, dont le département a accès au jeu
        public async Task<List<ColleagueOption>> GetColleaguesAsync(int employeeId, int gameId)
        {
            using var context = new AppDbContext();

            int companyId = await context.Employees
                .Where(e => e.EmployeeId == employeeId)
                .Select(e => e.Department.CompanyId)
                .FirstAsync();

            return await context.Employees
                .Where(e => e.EmployeeId != employeeId
                         && e.Department.CompanyId == companyId
                         && e.Department.Games.Any(g => g.GameId == gameId))
                .OrderBy(e => e.Firstname)
                .ThenBy(e => e.Lastname)
                .Select(e => new ColleagueOption(
                    e.EmployeeId,
                    e.Firstname + " " + e.Lastname + " (" + e.Department.Name + ")"))
                .ToListAsync();
        }

        // Envoie un défi. Lance une exception avec un message affichable si c'est refusé.
        public async Task SendDuelAsync(int challengerId, int opponentId, int dailyChallengeId)
        {
            if (challengerId == opponentId)
                throw new InvalidOperationException("Tu ne peux pas te défier toi-même.");

            using var context = new AppDbContext();

            // Le défiant doit avoir terminé la grille : son temps est celui à battre
            bool challengerFinished = await context.GameSessions.AnyAsync(s =>
                s.EmployeeId == challengerId
                && s.DailyChallengeId == dailyChallengeId
                && s.Status == Status.COMPLETED);

            if (!challengerFinished)
                throw new InvalidOperationException("Termine d'abord ta grille pour lancer un défi.");

            bool alreadySent = await context.Duels.AnyAsync(d =>
                d.ChallengerId == challengerId
                && d.OpponentId == opponentId
                && d.DailyChallengeId == dailyChallengeId);

            if (alreadySent)
                throw new InvalidOperationException("Tu as déjà défié ce collègue sur cette grille.");

            context.Duels.Add(new Duel
            {
                ChallengerId = challengerId,
                OpponentId = opponentId,
                DailyChallengeId = dailyChallengeId,
                CreatedAt = DateTime.Now
            });
            await context.SaveChangesAsync();
        }

        // Mes 10 derniers duels (reçus et envoyés), avec leur résultat calculé à partir des parties
        public async Task<List<DuelInfo>> GetDuelsAsync(int employeeId)
        {
            using var context = new AppDbContext();

            List<Duel> duels = await context.Duels
                .AsNoTracking()
                .Include(d => d.Challenger)
                .Include(d => d.Opponent)
                .Include(d => d.DailyChallenge)
                .Where(d => d.ChallengerId == employeeId || d.OpponentId == employeeId)
                .OrderByDescending(d => d.CreatedAt)
                .Take(10)
                .ToListAsync();

            // Les parties terminées sur les grilles de ces duels
            List<int> challengeIds = duels.Select(d => d.DailyChallengeId).Distinct().ToList();
            List<GameSession> finishedSessions = await context.GameSessions
                .AsNoTracking()
                .Where(s => s.Status == Status.COMPLETED
                         && s.DailyChallengeId != null
                         && challengeIds.Contains(s.DailyChallengeId.Value))
                .ToListAsync();

            var result = new List<DuelInfo>();
            foreach (Duel duel in duels)
            {
                TimeSpan? challengerTime = FindTime(finishedSessions, duel.ChallengerId, duel.DailyChallengeId);
                TimeSpan? opponentTime = FindTime(finishedSessions, duel.OpponentId, duel.DailyChallengeId);
                bool received = duel.OpponentId == employeeId;
                string difficulty = DifficultyLabel(duel.DailyChallenge.Difficulty);

                string description;
                if (received)
                {
                    description = $"{duel.Challenger.Firstname} {duel.Challenger.Lastname} te défie · {difficulty} · temps à battre {Format(challengerTime)}";
                }
                else
                {
                    description = $"Tu as défié {duel.Opponent.Firstname} {duel.Opponent.Lastname} · {difficulty} · ton temps {Format(challengerTime)}";
                }

                string status;
                if (opponentTime == null)
                {
                    // Le défié n'a pas encore terminé : en attente le jour même, expiré ensuite
                    status = duel.DailyChallenge.Date == DateTime.Today ? "⏳ En attente" : "⌛ Expiré";
                }
                else
                {
                    bool opponentWins = opponentTime < challengerTime;
                    bool iWin = received ? opponentWins : !opponentWins;
                    status = iWin ? "🏆 Gagné" : "❌ Perdu";
                }

                result.Add(new DuelInfo(description, status));
            }
            return result;
        }

        // Temps de résolution d'un joueur sur une grille, ou null s'il ne l'a pas terminée
        private static TimeSpan? FindTime(List<GameSession> sessions, int employeeId, int dailyChallengeId)
        {
            foreach (GameSession s in sessions)
            {
                if (s.EmployeeId == employeeId && s.DailyChallengeId == dailyChallengeId && s.CompletedAt != null)
                {
                    return s.CompletedAt.Value - s.StartedAt;
                }
            }
            return null;
        }

        // 8 min 34 s -> "8:34"
        private static string Format(TimeSpan? time)
        {
            if (time == null) return "—";
            return $"{(int)time.Value.TotalMinutes}:{time.Value.Seconds:00}";
        }

        private static string DifficultyLabel(Difficulty difficulty)
        {
            if (difficulty == Difficulty.EASY || difficulty == Difficulty.EASY_CASUAL) return "Facile";
            if (difficulty == Difficulty.MEDIUM || difficulty == Difficulty.MEDIUM_CASUAL) return "Normal";
            return "Difficile";
        }
    }
}
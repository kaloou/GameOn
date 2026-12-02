using System.Globalization;
using System.Text;
using GameOn.Models;
using GameOn.Models.Sudoku;
using Microsoft.EntityFrameworkCore;

namespace GameOn.Data
{
    // Données de démonstration (fausses mais cohérentes) pour l'accueil et le classement.
    // Les dates sont relatives à aujourd'hui : la démo est toujours "à jour".
    public static class DemoDataSeeder
    {
        public const string DemoPassword = "Demo1234!";
        private const int DayCount = 14; 

        private static readonly (string FirstName, string LastName, string Domain, int DepartmentId)[] Players =
        {
            ("Émilie", "Tremblay", "hourglass.test", 4),
            ("Sarah", "Côté", "hourglass.test", 4),
            ("Julien", "Bouchard", "hourglass.test", 5),
            ("Noémie", "Pelletier", "hourglass.test", 2),
            ("Marc-Antoine", "Gagnon", "hourglass.test", 1),
            ("Olivier", "Fortin", "math.test", 9),
            ("Camille", "Roy", "math.test", 8),
            ("Mathieu", "Morin", "math.test", 8),
            ("Léa", "Gauthier", "math.test", 6),
            ("Samuel", "Girard", "math.test", 9),
            ("Kevin", "Lavoie", "math.test", 10),
            ("Audrey", "Bélanger", "math.test", 7),
        };

        // Une vraie grille (et sa solution) pour tous les défis de démo
        private static readonly string[] DemoPuzzle =
        {
            "530070000", "600195000", "098000060", "800060003", "400803001",
            "700020006", "060000280", "000419005", "000080079"
        };
        private static readonly string[] DemoSolution =
        {
            "534678912", "672195348", "198342567", "859761423", "426853791",
            "713924856", "961537284", "287419635", "345286179"
        };

        // Points du jour selon le sujet : 10, 6, 3, 1 pour les 4 plus rapides
        private static readonly int[] PointsByRank = { 10, 6, 3, 1 };

        public static async Task SeedIfNeededAsync()
        {
            if (Environment.GetEnvironmentVariable("DEMO_DATA") != "true") return;

            using var context = new AppDbContext();

            // Déjà inséré ? (on teste le premier joueur de démo)
            string firstEmail = Email(Players[0]);
            if (await context.Employees.AnyAsync(e => e.Email == firstEmail)) return;

            var random = new Random(42); // toujours les mêmes données d'une base à l'autre
            string hash = BCrypt.Net.BCrypt.HashPassword(DemoPassword);
            string challengeData = BuildChallengeData();
            string finishedGameData = BuildFinishedGameData();

            var employees = Players
                .Select(p => new Employee(0, Email(p), p.FirstName, p.LastName, hash, Role.EMPLOYEE)
                {
                    DepartmentId = p.DepartmentId
                })
                .ToList();
            context.Employees.AddRange(employees);

            // Défis déjà présents (un seul défi par jour et par difficulté : index unique)
            DateTime firstDay = DateTime.Today.AddDays(-DayCount);
            var existingChallenges = await context.DailyChallenges
                .Where(c => c.Date >= firstDay && c.Date < DateTime.Today)
                .ToListAsync();

            Difficulty[] difficulties = { Difficulty.EASY, Difficulty.MEDIUM, Difficulty.HARD };

            for (int daysAgo = DayCount; daysAgo >= 1; daysAgo--)
            {
                DateTime day = DateTime.Today.AddDays(-daysAgo);

                foreach (Difficulty difficulty in difficulties)
                {
                    DailyChallenge challenge = existingChallenges
                        .FirstOrDefault(c => c.Date == day && c.Difficulty == difficulty)
                        ?? new DailyChallenge(0, day, challengeData, difficulty);
                    if (challenge.ChallengeId == 0)
                    {
                        context.DailyChallenges.Add(challenge);
                    }

                    // Environ la moitié des joueurs jouent chaque défi
                    var games = new List<(GameSession Session, Employee Player)>();
                    for (int i = 0; i < employees.Count; i++)
                    {
                        if (random.NextDouble() > 0.55) continue;

                        int baseMinutes = difficulty switch
                        {
                            Difficulty.EASY => 6,
                            Difficulty.MEDIUM => 10,
                            _ => 15
                        };
                        double level = 1 + i * 0.08;                  // les premiers de la liste sont plus rapides
                        double luck = 0.8 + random.NextDouble() * 0.5;
                        TimeSpan duration = TimeSpan.FromSeconds(baseMinutes * 60 * level * luck);

                        DateTime start = day.AddHours(8 + random.Next(0, 12)).AddMinutes(random.Next(0, 60));

                        var session = new GameSession(0, finishedGameData, start, Status.COMPLETED)
                        {
                            Employee = employees[i],
                            GameId = SeedData.SudokuGameId,
                            DailyChallenge = challenge,
                            CompletedAt = start + duration
                        };
                        context.GameSessions.Add(session);
                        games.Add((session, employees[i]));
                    }

                    // Classement du défi par temps de résolution, puis points
                    var ranking = games
                        .OrderBy(g => g.Session.CompletedAt!.Value - g.Session.StartedAt)
                        .ToList();

                    for (int rank = 0; rank < ranking.Count; rank++)
                    {
                        var (session, player) = ranking[rank];
                        int points = rank < PointsByRank.Length ? PointsByRank[rank] : 0;

                        context.GameScores.Add(new GameScore(0, ISOWeek.GetWeekOfYear(day), day, points)
                        {
                            Employee = player,
                            GameId = SeedData.SudokuGameId,
                            GameSession = session
                        });
                    }
                }
            }

            await context.SaveChangesAsync();
        }

        // "Émilie", "Tremblay", "hourglass.test" -> "emilie.tremblay@hourglass.test"
        private static string Email((string FirstName, string LastName, string Domain, int DepartmentId) p)
            => $"{WithoutAccents(p.FirstName)}.{WithoutAccents(p.LastName)}@{p.Domain}".ToLower();

        private static string WithoutAccents(string text)
            => new string(text.Normalize(NormalizationForm.FormD)
                              .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                              .ToArray());

        // Même format que la réponse de l'API : {"puzzle":[[5,3,null,...],...],"solution":[[...],...]}
        private static string BuildChallengeData()
        {
            static string Grid(string[] rows, bool emptyAsNull) =>
                "[" + string.Join(",", rows.Select(r =>
                    "[" + string.Join(",", r.Select(c => c == '0' && emptyAsNull ? "null" : c.ToString())) + "]")) + "]";

            return $"{{\"puzzle\":{Grid(DemoPuzzle, true)},\"solution\":{Grid(DemoSolution, false)}}}";
        }

        // Partie terminée : toutes les cases contiennent la solution, aucune note
        private static string BuildFinishedGameData()
        {
            var data = new SudokuSaveData
            {
                Valeurs = string.Concat(DemoSolution).Select(c => c - '0').ToArray()
            };
            return data.ToJson();
        }
    }
}
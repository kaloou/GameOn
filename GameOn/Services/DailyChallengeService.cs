using GameOn.Data;
using GameOn.Games.Sudoku;
using GameOn.Models;
using GameOn.Models.Sudoku;
using Microsoft.EntityFrameworkCore;

namespace GameOn.Services
{
    // Défis du jour : un par date et par difficulté (casual compris), enregistrés en base
    public class DailyChallengeService : IDailyChallengeProvider
    {
        public async Task<DailyChallenge> GetDailyChallengeAsync(Difficulty difficulty)
        {
            return await FindAsync(DateTime.Today, difficulty)
                ?? await GenerateAsync(DateTime.Today, difficulty);
        }

        private static async Task<DailyChallenge?> FindAsync(DateTime date, Difficulty difficulty)
        {
            using var context = new AppDbContext();
            return await context.DailyChallenges
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Date == date && c.Difficulty == difficulty);
        }

        // Génère et enregistre le défi. Si une autre exécution l'a enregistré entre-temps,
        // l'index unique (Date, Difficulty) refuse le doublon : on renvoie celui déjà en base
        private static async Task<DailyChallenge> GenerateAsync(DateTime date, Difficulty difficulty)
        {
            string json = await SudokuApi.GetSudokuPuzzleAsync(difficulty, date);
            var challenge = new DailyChallenge(0, date, json, difficulty);

            try
            {
                using var context = new AppDbContext();
                context.DailyChallenges.Add(challenge);
                await context.SaveChangesAsync();
                return challenge;
            }
            catch (DbUpdateException)
            {
                DailyChallenge? existing = await FindAsync(date, difficulty);
                if (existing == null) throw;
                return existing;
            }
        }

        // Génère en arrière-plan, les défis manquants d'aujourd'hui et de demain
        public async Task GenerateMissingDailyChallengesAsync(DateTime date)
        {
            date = date.Date;

            foreach (Difficulty difficulty in Enum.GetValues<Difficulty>())
            {
                DailyChallenge? challenge = await FindAsync(date, difficulty);

                if (challenge == null)
                {
                    await GenerateAsync(date, difficulty);
                }
            }
        }
    }
}

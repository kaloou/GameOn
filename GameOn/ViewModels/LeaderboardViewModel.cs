using GameOn.Commande;
using GameOn.Data;
using GameOn.Models;
using GameOn.Services;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameOn.ViewModels
{
    // Une ligne du classement
    public record LigneClassement(int Rank, string Initials, string Name, string Department, string BestTime, int Points)
    {
        public static LigneClassement From(PlayerScore p, int rank) => new(
            rank,
            $"{p.Employee.Firstname.FirstOrDefault()}{p.Employee.Lastname.FirstOrDefault()}".ToUpper(),
            $"{p.Employee.Firstname} {p.Employee.Lastname}",
            p.Employee.Department.Name,
            p.BestTime.TotalHours >= 1 ? p.BestTime.ToString(@"h\:mm\:ss") : p.BestTime.ToString(@"m\:ss"),
            p.Points);
    }

    public class LeaderboardViewModel : BaseViewModel
    {
        private const string AllDepartments = "Tous les départements";

        // Libellé affiché -> texte du sous-titre
        private static readonly Dictionary<string, string> Periods = new()
        {
            ["Today"] = "aujourd'hui",
            ["This week"] = "cette semaine",
            ["Last week"] = "la semaine dernière",
            ["All time"] = "depuis le début"
        };

        // Libellé affiché -> difficulté des défis classés
        private static readonly Dictionary<string, Difficulty> DifficultyByLabel = new()
        {
            ["Easy"] = Models.Difficulty.EASY,
            ["Normal"] = Models.Difficulty.MEDIUM,
            ["Hard"] = Models.Difficulty.HARD
        };

        private readonly ScoreService scores;
        private int loadVersion;

        public RelaisCommande BackCommand { get; }

        // ===== Filtres =====
        // (value ?? ancien : un Ctrl+clic peut désélectionner un choix, on garde alors le filtre actuel)
        public List<string> Games { get; } = new() { "Sudoku" };
        public List<string> Departments { get; } = new List<string> { AllDepartments }.Concat(SeedData.DepartmentNames).ToList();
        public List<string> Difficulties { get; } = new() { "Easy", "Normal", "Hard" };
        public List<string> DisplayedPeriods { get; } = Periods.Keys.ToList();

        private string game = "Sudoku";
        public string Game
        {
            get => game;
            set { game = value ?? game; OnAllPropertiesChanged(); _ = LoadAsync(); }
        }

        private string department = AllDepartments;
        public string Department
        {
            get => department;
            set { department = value ?? department; OnAllPropertiesChanged(); _ = LoadAsync(); }
        }

        private string difficulty = "Hard";
        public string Difficulty
        {
            get => difficulty;
            set { difficulty = value ?? difficulty; OnAllPropertiesChanged(); _ = LoadAsync(); }
        }

        private string period = "Last week";
        public string Period
        {
            get => period;
            set { period = value ?? period; OnAllPropertiesChanged(); _ = LoadAsync(); }
        }

        // Ex. : "Sudoku · Hard · la semaine dernière"
        public string Subtitle => $"{Game} · {Difficulty} · {Periods[Period]}";

        private List<LigneClassement> rows = new();
        public List<LigneClassement> Rows
        {
            get => rows;
            private set { rows = value; OnPropertyChanged(); }
        }

        public LeaderboardViewModel(ScoreService scores, Action back)
        {
            this.scores = scores;
            BackCommand = new RelaisCommande(back);
        }

        // Clôture les jours passés puis charge le classement selon les filtres
        public async Task LoadAsync()
        {
            int version = ++loadVersion;
            DateTime today = DateTime.Today;
            DateTime monday = LeaderboardService.WeekStart(today);

            (DateTime? from, DateTime to) = Period switch
            {
                "Today" => (today, today),
                "This week" => (monday, today),
                "Last week" => (monday.AddDays(-7), monday.AddDays(-1)),
                _ => ((DateTime?)null, today)
            };

            try
            {
                await scores.FinalizePastDaysAsync();
                List<PlayerScore> ranking = await scores.GetLeaderboardAsync(
                    SeedData.SudokuGameId, DifficultyByLabel[Difficulty], from, to);
                if (version != loadVersion) return;

                // Points gagnés contre toute l'entreprise ; le rang est recalculé dans le département filtré
                // ponytail: le filtre "Jeu" ne propose que le Sudoku pour l'instant
                Rows = ranking
                    .Where(p => Department == AllDepartments || p.Employee.Department.Name == Department)
                    .Select((p, i) => LigneClassement.From(p, i + 1))
                    .ToList();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Erreur dans le chargement du classement : {ex.Message}");
                Rows = new();
            }
        }

    }
}

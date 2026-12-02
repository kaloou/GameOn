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
        private readonly LeaderboardService leaderboard;
        private readonly SessionService session;
        private int loadVersion;

        public RelaisCommande BackCommand { get; }
        public RelaisCommande HallOfFameCommand { get; }

        // ===== Filtres =====
        // (null : un Ctrl+clic peut désélectionner un choix, on garde alors le filtre actuel)
        public List<string> Games { get; } = new() { "Sudoku" };
        // Départements de la compagnie du joueur qui ont accès au jeu (chargés à l'ouverture)
        private List<string> departments = new() { AllDepartments };
        public List<string> Departments
        {
            get => departments;
            private set { departments = value; OnPropertyChanged(); }
        }
        public List<string> Difficulties { get; } = new() { "Easy", "Normal", "Hard" };
        public List<string> DisplayedPeriods { get; } = Periods.Keys.ToList();

        private string game = "Sudoku";
        public string Game
        {
            get => game;
            set { if (value == null || value == game) return; game = value; OnAllPropertiesChanged(); _ = LoadAsync(); }
        }

        private string department = AllDepartments;
        public string Department
        {
            get => department;
            set { if (value == null || value == department) return; department = value; OnAllPropertiesChanged(); _ = LoadAsync(); }
        }

        private string difficulty = "Hard";
        public string Difficulty
        {
            get => difficulty;
            set { if (value == null || value == difficulty) return; difficulty = value; OnAllPropertiesChanged(); _ = LoadAsync(); }
        }

        private string period = "Last week";
        public string Period
        {
            get => period;
            set { if (value == null || value == period) return; period = value; OnAllPropertiesChanged(); _ = LoadAsync(); }
        }

        // Ex. : "Sudoku · Hard · la semaine dernière"
        public string Subtitle => $"{Game} · {Difficulty} · {Periods[Period]}";

        private List<LigneClassement> rows = new();
        public List<LigneClassement> Rows
        {
            get => rows;
            private set { rows = value; OnPropertyChanged(); }
        }

        public LeaderboardViewModel(ScoreService scores, LeaderboardService leaderboard, SessionService session, Action back, Action hallOfFame)
        {
            this.scores = scores;
            this.leaderboard = leaderboard;
            this.session = session;
            BackCommand = new RelaisCommande(back);
            HallOfFameCommand = new RelaisCommande(hallOfFame);
        }

        // À l'ouverture de la page : départements de la compagnie du joueur, puis classement
        public async Task OpenAsync()
        {
            if (session.User == null) return; // page réservée aux joueurs connectés

            try
            {
                Departments = new List<string> { AllDepartments }
                    .Concat(await leaderboard.GetDepartmentNamesAsync(session.User.Department.CompanyId, SeedData.SudokuGameId))
                    .ToList();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Erreur dans le chargement des départements : {ex.Message}");
            }

            // Un autre joueur s'est connecté depuis : son département filtré n'existe peut-être pas ici
            if (!Departments.Contains(department))
            {
                department = AllDepartments;
                OnPropertyChanged(nameof(Department));
            }

            await LoadAsync();
        }

        // Clôture les jours passés puis charge le classement de la compagnie du joueur selon les filtres
        private async Task LoadAsync()
        {
            if (session.User == null) return;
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
                // Points provisoires (parties pas encore clôturées) seulement pour "Today"
                List<PlayerScore> ranking = await scores.GetLeaderboardAsync(
                    session.User.Department.CompanyId, SeedData.SudokuGameId, DifficultyByLabel[Difficulty], from, to,
                    live: Period == "Today");
                if (version != loadVersion) return;

                // Points gagnés contre toute la compagnie ; le rang est recalculé dans le département filtré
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

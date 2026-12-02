using GameOn.Commande;
using GameOn.Data;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameOn.ViewModels
{
    // Une ligne du classement
    public record LigneClassement(int Rank, string Initials, string Name, string Department, string BestTime, int Points);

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

        // ponytail: données d'exemple de la maquette, à remplacer par les GameScore quand le calcul des scores existera
        private static readonly List<LigneClassement> Sample = new()
        {
            new(0, "ÉT", "Émilie Tremblay", "Développement", "8:34", 45),
            new(0, "SC", "Sarah Côté", "Développement", "8:26", 28),
            new(0, "JB", "Julien Bouchard", "Assurance qualité", "8:09", 24),
            new(0, "NP", "Noémie Pelletier", "Analyse d'affaires", "10:18", 20),
            new(0, "MA", "Marc-Antoine Gagnon", "Gestion de projet", "9:55", 6),
            new(0, "OF", "Olivier Fortin", "Développement", "10:36", 6),
            new(0, "CR", "Camille Roy", "Analyse d'applications", "13:07", 6),
            new(0, "MM", "Mathieu Morin", "Analyse d'applications", "14:04", 3),
            new(0, "LG", "Léa Gauthier", "Gestion de projet", "11:35", 1),
            new(0, "SG", "Samuel Girard", "Développement", "13:11", 1),
            new(0, "KL", "Kevin Lavoie", "Assurance qualité", "13:05", 0),
            new(0, "AB", "Audrey Bélanger", "Analyse d'affaires", "18:01", 0),
        };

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
            set { game = value ?? game; OnAllPropertiesChanged(); }
        }

        private string department = AllDepartments;
        public string Department
        {
            get => department;
            set { department = value ?? department; OnAllPropertiesChanged(); }
        }

        private string difficulty = "Hard";
        public string Difficulty
        {
            get => difficulty;
            set { difficulty = value ?? difficulty; OnAllPropertiesChanged(); }
        }

        private string period = "Last week";
        public string Period
        {
            get => period;
            set { period = value ?? period; OnAllPropertiesChanged(); }
        }

        // Ex. : "Sudoku · Hard · la semaine dernière"
        public string Subtitle => $"{Game} · {Difficulty} · {Periods[Period]}";

        // Classement filtré, rangs recalculés
        // ponytail: seul le département filtre les données d'exemple ; jeu, difficulté et période filtreront les vrais scores
        public List<LigneClassement> Rows =>
            Sample.Where(l => Department == AllDepartments || l.Department == Department)
                   .Select((l, i) => l with { Rank = i + 1 })
                   .ToList();

        public LeaderboardViewModel(Action back)
        {
            BackCommand = new RelaisCommande(back);
        }

    }
}

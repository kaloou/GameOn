using GameOn.Data;
using GameOn.Services;

namespace GameOn.ViewModels
{
    // Une carte du Hall of Fame : le champion d'un département
    public record LigneHallOfFame(int Rank, string Department, string Initials, string Name, string Company, int Points)
    {
        public string DepartmentLabel => Department.ToUpper();
    }

    // Visible sans être connecté : toutes les compagnies, une seule personne par département
    public class HallOfFameViewModel : BaseViewModel
    {
        private const string AllCompanies = "Toutes les entreprises";

        private readonly ScoreService scores;
        private List<Champion> champions = new();

        private List<string> companies = new() { AllCompanies };
        public List<string> Companies
        {
            get => companies;
            private set { companies = value; OnPropertyChanged(); }
        }

        // (null : un Ctrl+clic peut désélectionner le choix, on garde alors le filtre actuel)
        private string company = AllCompanies;
        public string Company
        {
            get => company;
            set
            {
                if (value == null || value == company) return;
                company = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(Rows));
            }
        }

        // Champions filtrés par compagnie, rangs recalculés
        public List<LigneHallOfFame> Rows =>
            champions.Where(c => Company == AllCompanies || c.Company == Company)
                     .Select((c, i) => new LigneHallOfFame(
                         i + 1,
                         c.Department,
                         $"{c.Firstname.FirstOrDefault()}{c.Lastname.FirstOrDefault()}".ToUpper(),
                         $"{c.Firstname} {c.Lastname}",
                         c.Company,
                         c.Points))
                     .ToList();

        public HallOfFameViewModel(ScoreService scores)
        {
            this.scores = scores;
        }

        // À chaque ouverture : clôture les jours passés puis recharge les champions
        public async Task OpenAsync()
        {
            try
            {
                await scores.FinalizePastDaysAsync();
                champions = await scores.GetHallOfFameAsync(SeedData.SudokuGameId);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Erreur dans le chargement du Hall of Fame : {ex.Message}");
                champions = new();
            }

            Companies = new List<string> { AllCompanies }
                .Concat(champions.Select(c => c.Company).Distinct().Order())
                .ToList();
            if (!Companies.Contains(company))
            {
                company = AllCompanies;
                OnPropertyChanged(nameof(Company));
            }
            OnPropertyChanged(nameof(Rows));
        }
    }
}

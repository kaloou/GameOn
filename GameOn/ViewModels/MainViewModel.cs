using GameOn.Commande;
using GameOn.Data;
using GameOn.Games.BattleRobot;
using GameOn.Models.Sudoku;
using GameOn.Services;
using GameOn.Views;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using System.Windows;

namespace GameOn.ViewModels
{
    public class MainViewModel : BaseViewModel
    {

        private readonly AuthService _auth = new AuthService();
        private readonly GameSessionService _sessions = new GameSessionService();
        private readonly LeaderboardService _leaderboard = new LeaderboardService();
        private readonly ScoreService _scores = new ScoreService();
        private readonly DuelService _duels = new DuelService();

        private readonly IDailyChallengeProvider _challenges = new DailyChallengeService();

        private readonly AdminService admin;
        public SessionService Session { get; } = new SessionService();

        private BaseViewModel _currentViewModel;

        public LoginViewModel LoginVM { get; }
        public RegisterViewModel RegisterVM { get; }
        public HomeViewModel HomeVM { get; }
        public GameViewModel GameVM { get; }
        public LeaderboardViewModel LeaderboardVM { get; }
        public HallOfFameViewModel HallOfFameVM { get; }
        public SudokuViewModel? SudokuVM { get; private set; }
        public AdminViewModel AdminVM { get; }

        public RelaisCommande LogoutCommand { get; }
        public RelaisCommande HomeCommand { get; }
        public RelaisCommande GamesCommand { get; }
        public RelaisCommande LeaderboardCommand { get; }
        public RelaisCommande HallOfFameCommand { get; }
        public RelaisCommande LoginCommand { get; }
        public RelaisCommande AdminCommand { get; }

        public RelaisCommande SudokuCommand { get; }


        // Nom de la page ouverte, pour souligner son lien dans la barre du haut
        public string CurrentPage => _currentViewModel.GetType().Name;

        public BaseViewModel CurrentViewModel
        {
            get => _currentViewModel;
            set
            {
                if (value is not AdminViewModel || Session.IsAdmin)
                {
                    if (value != null && value != _currentViewModel)
                    {
                        // On quitte une partie de Sudoku : sauvegarde de l'état final
                        if (_currentViewModel is SudokuViewModel game)
                        {
                            _ = game.QuitAsync();
                        }

                        _currentViewModel = value;
                        OnPropertyChanged();
                        OnPropertyChanged(nameof(CurrentPage));

                        if (value is HomeViewModel home)
                        {
                            _ = home.RefreshAsync();
                        }

                        // Classement rechargé à chaque ouverture
                        if (value is LeaderboardViewModel leaderboard)
                        {
                            _ = leaderboard.OpenAsync();
                        }

                        if (value is HallOfFameViewModel hallOfFame)
                        {
                            _ = hallOfFame.OpenAsync();
                        }

                        if (value is AdminViewModel admin)
                        {
                            _ = admin.OpenAsync();
                        }

                        if (value is GameViewModel)
                        {
                            _ = UpdateAccessibleGamesAsync();
                        }
                    }
                }                
            }
        }

        // Appelée à la fermeture de l'application
        public async Task QuitAsync()
        {
            if (CurrentViewModel is SudokuViewModel game)
            {
                await game.QuitAsync();
            }
        }

        public MainViewModel()
        {
            admin = new AdminService(Session);

            AdminVM = new AdminViewModel(admin, Session, UpdateAccessibleGamesAsync);

            AdminCommand = new RelaisCommande(() => CurrentViewModel = AdminVM, () => Session.IsAdmin);

            LoginVM = new LoginViewModel(
                        _auth,
                        Session,
                        goToRegistration: () => CurrentViewModel = RegisterVM,
                        loginSucceeded: () => CurrentViewModel = HomeVM);

            RegisterVM = new RegisterViewModel(
                        _auth,
                        Session,
                        back: () => CurrentViewModel = LoginVM,
                        registrationSucceeded: () => CurrentViewModel = HomeVM);

            HomeVM = new HomeViewModel(
                        viewGames: () => CurrentViewModel = GameVM,
                        play: StartSudoku,
                        viewLeaderboard: ShowLeaderboard,
                        leaderboard: _leaderboard,
                        scores: _scores,
                        session: Session,
                        duels: _duels);


            GameVM = new GameViewModel(
                back: () => CurrentViewModel = HomeVM,
                play: () => StartSudoku(),
                battleRobot: StartBattleRobot,
                blackOps: StartBlackOps);

            LeaderboardVM = new LeaderboardViewModel(_scores, _leaderboard, Session,
                back: () => CurrentViewModel = HomeVM,
                hallOfFame: () => CurrentViewModel = HallOfFameVM);

            // Visible sans être connecté
            HallOfFameVM = new HallOfFameViewModel(_scores);

            HomeCommand = new RelaisCommande(() => CurrentViewModel = HomeVM);
            GamesCommand = new RelaisCommande(() => CurrentViewModel = GameVM);
            LeaderboardCommand = new RelaisCommande(ShowLeaderboard);
            HallOfFameCommand = new RelaisCommande(() => CurrentViewModel = HallOfFameVM);
            LoginCommand = new RelaisCommande(() => CurrentViewModel = LoginVM);
            SudokuCommand = new RelaisCommande(() => StartSudoku());

            LogoutCommand = new RelaisCommande(() =>
            {
                Session.Close();
                CurrentViewModel = HomeVM;
            });


            // À chaque connexion / déconnexion, la liste des jeux suit le département du joueur
            Session.PropertyChanged += async (_, e) =>
            {
                if (e.PropertyName == nameof(SessionService.User))
                {
                    _ = HomeVM.RefreshAsync(); // le top de la semaine suit la compagnie du joueur
                    await UpdateAccessibleGamesAsync();
                }
            };

            _currentViewModel = HomeVM;
        }

        // Déconnecté : les jeux restent visibles (cliquer renvoie vers la connexion)
        private async Task UpdateAccessibleGamesAsync()
        {
            if (!Session.IsLoggedIn)
            {
                GameVM.SudokuVisible = GameVM.BattleRobotVisible = GameVM.BlackOpsVisible = true;
                return;
            }

            try
            {
                int departmentId = Session.User!.DepartmentId;
                GameVM.SudokuVisible = await _sessions.IsAccessibleAsync(departmentId, SeedData.SudokuGameId);
                GameVM.BattleRobotVisible = await _sessions.IsAccessibleAsync(departmentId, SeedData.BattleRobotGameId);
                GameVM.BlackOpsVisible = await _sessions.IsAccessibleAsync(departmentId, SeedData.BlackOpsGameId);
            }
            catch (Exception)
            {
                // Base injoignable : on laisse les jeux affichés, le clic affichera l'erreur
                GameVM.SudokuVisible = GameVM.BattleRobotVisible = GameVM.BlackOpsVisible = true;
            }
        }

        // Le classement de la compagnie n'est visible que connecté
        private void ShowLeaderboard()
        {
            CurrentViewModel = Session.IsLoggedIn ? LeaderboardVM : LoginVM;
        }

        private async Task FinalizeScoresAsync()
        {
            try
            {
                await _scores.FinalizePastDaysAsync();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Erreur dans le calcul des scores : {ex.Message}");
            }
        }

        // Tout jeu demande d'être connecté, et accessible au département du joueur
        private async Task<bool> CanPlayAsync(int gameId, string gameName)
        {
            if (!Session.IsLoggedIn)
            {
                CurrentViewModel = LoginVM;
                return false;
            }

            bool accessible;
            try
            {
                accessible = await _sessions.IsAccessibleAsync(Session.User!.DepartmentId, gameId);
            }
            catch (Exception)
            {
                MessageWindow.Show("Connexion impossible", "Connexion à la base de données impossible. Réessayez plus tard.");
                return false;
            }

            if (!accessible)
            {
                MessageWindow.Show("Accès refusé", $"{gameName} n'est pas disponible pour votre département.");
            }
            return accessible;
        }

        // Lancement du Sudoku après sélection de la difficulté
        private async void StartSudoku(string level = "Normal")
        {
            if (!await CanPlayAsync(SeedData.SudokuGameId, "Le Sudoku")) return;

            // Premier joueur après minuit : clôture les scores des jours passés (en arrière-plan)
            _ = FinalizeScoresAsync();

            DifficultyWindow window = new DifficultyWindow(level);

            if (MessageWindow.ShowOver(window) == true)
            {
                SudokuVM = new SudokuViewModel(
                            back: () => CurrentViewModel = HomeVM,
                            difficulty: window.SelectedDifficulty,
                            session: Session,
                            sessions: _sessions,
                            challenges: _challenges,
                            duels: _duels,
                            scores: _scores);
                OnPropertyChanged(nameof(SudokuVM));
                CurrentViewModel = SudokuVM;
            }
        }

        // Battle Robot : jeu console d'un autre dépôt, lancé en duel local (pas de score enregistré)
        private async void StartBattleRobot()
        {
            if (!await CanPlayAsync(SeedData.BattleRobotGameId, "Battle Robot")) return;

            try
            {
                BattleRobotLauncher.StartLocalDuel();
            }
            catch (Win32Exception)
            {
                MessageWindow.Show("Jeu introuvable", "Battle Robot est introuvable : lancez \"git submodule update --init\" puis recompilez la solution.");
            }
        }

        // Black Ops : jeu navigateur, ouvert dans le navigateur par défaut (pas de score enregistré)
        private const string BlackOpsUrl = "https://vel.gg/bsz";

        private async void StartBlackOps()
        {
            if (!await CanPlayAsync(SeedData.BlackOpsGameId, "Black Ops")) return;

            try
            {
                Process.Start(new ProcessStartInfo(BlackOpsUrl) { UseShellExecute = true });
            }
            catch (Win32Exception)
            {
                MessageWindow.Show("Black Ops", "Impossible d'ouvrir le navigateur.");
            }
        }





    }
}

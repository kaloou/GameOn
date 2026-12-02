using GameOn.Commande;
using GameOn.Data;
using GameOn.Models;
using GameOn.Services;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace GameOn.ViewModels
{
    public class HomeViewModel : BaseViewModel
    {
        public RelaisCommande ViewGamesCommand { get; }
        public RelaisCommande PlayCommand { get; }
        public RelaisCommande LeaderboardCommand { get; }
        private readonly LeaderboardService leaderboard;
        private readonly ScoreService scores;
        private readonly SessionService session;

        // Top 5 de la semaine (niveau Normal)
        private List<LigneClassement> weekTop = new();
        public List<LigneClassement> WeekTop
        {
            get => weekTop;
            private set { weekTop = value; OnPropertyChanged(); }
        }

        
        public string WeekSubtitle => $"Sudoku · Normal · semaine {ISOWeek.GetWeekOfYear(DateTime.Today)}";

        
        private string lastWeekWinner = string.Empty;
        public string LastWeekWinner
        {
            get => lastWeekWinner;
            private set { lastWeekWinner = value; OnPropertyChanged(); }
        }

        private string todayActivityText = string.Empty;
        public string TodayActivityText
        {
            get => todayActivityText;
            private set { todayActivityText = value; OnPropertyChanged(); }
        }

        public string ChallengeDate =>
            $"Défi du {DateTime.Today.ToString("d MMMM", new CultureInfo("fr-CA"))}";


        public HomeViewModel(Action viewGames, Action play, Action viewLeaderboard, LeaderboardService leaderboard, ScoreService scores, SessionService session)
        {
            ViewGamesCommand = new RelaisCommande(viewGames);
            PlayCommand = new RelaisCommande(play);
            LeaderboardCommand = new RelaisCommande(viewLeaderboard);

            this.leaderboard = leaderboard;
            this.scores = scores;
            this.session = session;
            _ = RefreshAsync();
        }

        // Recharge les infos de l'accueil (au démarrage et à chaque retour sur l'accueil)
        public async Task RefreshAsync()
        {
            try
            {
                // Top de la semaine (niveau Normal)
                DateTime thisWeek = LeaderboardService.WeekStart(DateTime.Today);
                DateTime lastWeek = thisWeek.AddDays(-7);

                // Classement de la compagnie du joueur, mêmes chiffres que la page Leaderboard (points clôturés seulement)
                List<LigneClassement> winner = new();
                if (session.User == null)
                {
                    WeekTop = new();
                }
                else
                {
                    int companyId = session.User.Department.CompanyId;
                    await scores.FinalizePastDaysAsync();

                    List<PlayerScore> week = await scores.GetLeaderboardAsync(companyId, SeedData.SudokuGameId, Difficulty.MEDIUM, thisWeek, DateTime.Today, live: false);
                    WeekTop = week.Take(5).Select((p, i) => LigneClassement.From(p, i + 1)).ToList();

                    // Grand gagnant de la semaine dernière
                    winner = (await scores.GetLeaderboardAsync(companyId, SeedData.SudokuGameId, Difficulty.MEDIUM, lastWeek, thisWeek.AddDays(-1), live: false))
                        .Take(1).Select((p, i) => LigneClassement.From(p, i + 1)).ToList();
                }

                if (winner.Count == 0)
                {
                    LastWeekWinner = string.Empty;
                }
                else
                {
                    LastWeekWinner = $"👑 Grand gagnant semaine {ISOWeek.GetWeekOfYear(lastWeek)} : {winner[0].Name} · {winner[0].Points} pts";
                }

                // Activité du jour (carte Sudoku du jour)
                int players = await leaderboard.CountPlayersTodayAsync(SeedData.SudokuGameId);
                int completed = await leaderboard.CountCompletedTodayAsync(SeedData.SudokuGameId);

                if (players == 0)
                {
                    TodayActivityText = "Sois le premier à jouer aujourd'hui !";
                }
                else
                {
                    TodayActivityText = $"{players} joueur(s) aujourd'hui · {completed} grille(s) terminée(s)";
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Infos de l'accueil indisponibles : {ex.Message}");
            }
        }
    }
}

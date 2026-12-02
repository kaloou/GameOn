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

        // Top 5 de la semaine (niveau Normal)
        private List<PlayerRanking> weekTop = new();
        public List<PlayerRanking> WeekTop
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


        public HomeViewModel(Action viewGames, Action play, Action viewLeaderboard, LeaderboardService leaderboard)
        {
            ViewGamesCommand = new RelaisCommande(viewGames);
            PlayCommand = new RelaisCommande(play);
            LeaderboardCommand = new RelaisCommande(viewLeaderboard);

            this.leaderboard = leaderboard;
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

                WeekTop = await leaderboard.GetWeekRankingAsync(thisWeek, Difficulty.MEDIUM, 5);

                // Grand gagnant de la semaine dernière
                List<PlayerRanking> winner = await leaderboard.GetWeekRankingAsync(lastWeek, Difficulty.MEDIUM, 1);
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

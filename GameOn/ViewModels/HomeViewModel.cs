using GameOn.Commande;
using System;
using System.Collections.Generic;
using System.Text;
using System.Globalization;
using GameOn.Models;
using GameOn.Services;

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

        public HomeViewModel(Action viewGames, Action play, Action viewLeaderboard, LeaderboardService leaderboard)
        {
            ViewGamesCommand = new RelaisCommande(viewGames);
            PlayCommand = new RelaisCommande(play);
            LeaderboardCommand = new RelaisCommande(viewLeaderboard);

            this.leaderboard = leaderboard;
            _ = RefreshAsync();
        }

        // Recharge le classement (au démarrage et à chaque retour sur l'accueil)
        public async Task RefreshAsync()
        {
            try
            {
                DateTime thisWeek = LeaderboardService.WeekStart(DateTime.Today);
                DateTime lastWeek = thisWeek.AddDays(-7);

                WeekTop = await leaderboard.GetWeekRankingAsync(thisWeek, Difficulty.MEDIUM, 5);

                var winner = await leaderboard.GetWeekRankingAsync(lastWeek, Difficulty.MEDIUM, 1);
                LastWeekWinner = winner.Count == 0
                    ? string.Empty
                    : $"👑 Grand gagnant semaine {ISOWeek.GetWeekOfYear(lastWeek)} : {winner[0].Name} · {winner[0].Points} pts";
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Classement de l'accueil indisponible : {ex.Message}");
            }
        }
    }
}

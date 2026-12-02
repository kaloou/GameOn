using GameOn.Commande;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameOn.ViewModels
{
    public class HomeViewModel : BaseViewModel
    {
        public RelaisCommande ViewGamesCommand { get; }
        public RelaisCommande PlayCommand { get; }
        public RelaisCommande LeaderboardCommand { get; }

        public HomeViewModel(Action viewGames, Action play, Action viewLeaderboard)
        {
            ViewGamesCommand = new RelaisCommande(viewGames);
            PlayCommand = new RelaisCommande(play);
            LeaderboardCommand = new RelaisCommande(viewLeaderboard);
        }
    }
}

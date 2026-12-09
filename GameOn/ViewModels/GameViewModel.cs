using GameOn.Commande;
using System.Windows.Threading;

namespace GameOn.ViewModels
{
    public class GameViewModel : BaseViewModel
    {
        public RelaisCommande BackCommand { get; }
        public RelaisCommande PlayCommand { get; }
        public RelaisCommande BattleRobotCommand { get; }
        public RelaisCommande BlackOpsCommand { get; }

        public string RemainingTime => (DateTime.Today.AddDays(1) - DateTime.Now).ToString(@"hh\:mm\:ss");
        public double DayProgress => DateTime.Now.TimeOfDay.TotalDays;

        // Chaque jeu n'apparaît que s'il est accessible au département du joueur
        private bool sudokuVisible = true;
        public bool SudokuVisible
        {
            get => sudokuVisible;
            set { sudokuVisible = value; OnPropertyChanged(); }
        }

        private bool battleRobotVisible = true;
        public bool BattleRobotVisible
        {
            get => battleRobotVisible;
            set { battleRobotVisible = value; OnPropertyChanged(); }
        }

        private bool blackOpsVisible = true;
        public bool BlackOpsVisible
        {
            get => blackOpsVisible;
            set { blackOpsVisible = value; OnPropertyChanged(); }
        }

        public GameViewModel(Action back, Action play, Action battleRobot, Action blackOps)
        {
            BackCommand = new RelaisCommande(back);
            PlayCommand = new RelaisCommande(play);
            BattleRobotCommand = new RelaisCommande(battleRobot);
            BlackOpsCommand = new RelaisCommande(blackOps);

            var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            timer.Tick += (_, _) => OnAllPropertiesChanged();
            timer.Start();
        }
    }
}

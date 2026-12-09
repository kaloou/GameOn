using GameOn.Commande;
using System.Windows.Threading;

namespace GameOn.ViewModels
{
    public class GameViewModel : BaseViewModel
    {
        public RelaisCommande BackCommand { get; }
        public RelaisCommande PlayCommand { get; }
        public RelaisCommande BattleRobotCommand { get; }

        public string RemainingTime => (DateTime.Today.AddDays(1) - DateTime.Now).ToString(@"hh\:mm\:ss");
        public double DayProgress => DateTime.Now.TimeOfDay.TotalDays;

        // Le Sudoku n'apparaît que s'il est accessible au département du joueur
        private bool sudokuVisible = true;
        public bool SudokuVisible
        {
            get => sudokuVisible;
            set { sudokuVisible = value; OnPropertyChanged(); }
        }

        public GameViewModel(Action back, Action play, Action battleRobot)
        {
            BackCommand = new RelaisCommande(back);
            PlayCommand = new RelaisCommande(play);
            BattleRobotCommand = new RelaisCommande(battleRobot);

            var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            timer.Tick += (_, _) => OnAllPropertiesChanged();
            timer.Start();
        }
    }
}

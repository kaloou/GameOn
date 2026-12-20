using GameOn.Models;
using System.Windows;

namespace GameOn.Views
{
    /// <summary>
    /// Logique d'interaction pour DifficultyWindow.xaml
    /// </summary>
    public partial class DifficultyWindow : Window
    {
        // Difficulté choisie par le joueur
        public Difficulty SelectedDifficulty { get; private set; }

        // level : niveau présélectionné (Easy, Normal ou Hard)
        public DifficultyWindow(string level)
        {
            InitializeComponent();
            LevelList.SelectedItem = level;
        }

        private void Play_Button_Click(object sender, RoutedEventArgs e)
        {
            // -1 : un Ctrl+clic a désélectionné un choix
            if (LevelList.SelectedIndex < 0 || ModeList.SelectedIndex < 0) return;

            bool casual = ModeList.SelectedIndex == 1;
            SelectedDifficulty = LevelList.SelectedIndex switch
            {
                0 => casual ? Difficulty.EASY_CASUAL : Difficulty.EASY,
                1 => casual ? Difficulty.MEDIUM_CASUAL : Difficulty.MEDIUM,
                _ => casual ? Difficulty.HARD_CASUAL : Difficulty.HARD
            };
            DialogResult = true;
        }
    }
}

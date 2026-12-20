using GameOn.Models.Sudoku;
using GameOn.ViewModels;
using System;
using System.Collections.Generic;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace GameOn.Views
{
    /// <summary>
    /// Logique d'interaction pour Sudoku.xaml
    /// </summary>
    public partial class SudokuView : UserControl
    {
        public SudokuView()
        {
            InitializeComponent();
        }

        private SudokuViewModel? ViewModel => DataContext as SudokuViewModel;

        // Sélection d'une case à la souris
        private void Cell_Click(object sender, RoutedEventArgs e)
        {
            ViewModel?.SelectCell(((FrameworkElement)sender).DataContext as SudokuCell);
            Focus(); // le clavier agit ensuite sur cette case
        }

        // Pavé numérique à l'écran
        private void Number_Click(object sender, RoutedEventArgs e)
        {
            if (((FrameworkElement)sender).DataContext is NumberKey key)
            {
                ViewModel?.EnterNumber(key.Number);
            }
        }

        // Clavier : chiffres 1 à 9, flèches, Retour arrière / Suppr et N pour les notes
        private void UserControl_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (ViewModel is not { IsFinished: false } vm
                || (Keyboard.Modifiers & (ModifierKeys.Control | ModifierKeys.Alt)) != 0) return;

            switch (e.Key)
            {
                case >= Key.D1 and <= Key.D9: vm.EnterNumber(e.Key - Key.D0); break;
                case >= Key.NumPad1 and <= Key.NumPad9: vm.EnterNumber(e.Key - Key.NumPad0); break;
                case Key.Back or Key.Delete: vm.EraseCell(); break;
                case Key.Up: vm.MoveSelection(-1, 0); break;
                case Key.Down: vm.MoveSelection(1, 0); break;
                case Key.Left: vm.MoveSelection(0, -1); break;
                case Key.Right: vm.MoveSelection(0, 1); break;
                case Key.N: vm.SwitchNoteMode(); break;
                default: return;
            }
            e.Handled = true;
        }

        // Suppression de l'intégralité des valeurs insérées par le joueur dans la grille
        private void ResetGrid_Button_Click(object sender, RoutedEventArgs e)
        {
            if (MessageWindow.Show("Réinitialiser la grille ?", "Tous vos chiffres et vos notes seront perdus. Le chrono continue.",
                                   "Réinitialiser", "Annuler"))
            {
                ViewModel?.ResetGrid();
            }
        }

        private void EraseCell_Button_Click(object sender, RoutedEventArgs e) => ViewModel?.EraseCell();

        private void SwitchNoteMode_Click(object sender, RoutedEventArgs e) => ViewModel?.SwitchNoteMode();

        // Affichage de la réponse de la case sélectionnée par le joueur (uniquement disponible pour le mode Casual en production)
        private void GiveCellAnswer_Click(object sender, RoutedEventArgs e) => ViewModel?.RevealCell();

        // Confirmation de la grille (détermine si les valeurs insérées par le joueur sont les bonnes)
        // puis termine la partie et enregistre le résultat
        private async void ConfirmGrid_Button_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is SudokuViewModel viewModel)
            {
                if (!viewModel.IsGridValid())
                {
                    MessageWindow.Show("Pas tout à fait…", "Au moins un chiffre est mal placé. Corrigez la grille, puis confirmez à nouveau.");
                    return;
                }

                try
                {
                    TimeSpan? time = await viewModel.CompleteGameAsync();

                    if (time != null)
                    {
                        MessageWindow.Show("Félicitations !", $"Grille validée en {viewModel.FormattedTime}.");
                    }
                    else
                    {
                        MessageWindow.Show("Résultat non enregistré", "Grille validée, mais le résultat n'a pas pu être enregistré.");
                    }
                }
                catch (Exception ex)
                {
                    // async void : une exception non attrapée ferait planter l'application
                    MessageWindow.Show("Résultat non enregistré", $"Erreur lors de l'enregistrement du résultat : {ex.Message}");
                }
            }
        }

        // [TEMPORAIRE] Affichage de la solution
        private void SolveGrid_Button_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is SudokuViewModel viewModel)
            {
                viewModel.SolveGrid();
            }
        }

        // Arrêt de l'actualisation du chrono (lorsque le joueur quitte la page)
        private void UserControl_Unloaded(object sender, RoutedEventArgs e)
        {
            if (DataContext is SudokuViewModel viewModel)
            {
                viewModel.StopTimer();
            }
        }

        // Relance de l'actualisation du chrono (lorsque le joueur revient sur la page)
        private void UserControl_Loaded(object sender, RoutedEventArgs e)
        {
            if (DataContext is SudokuViewModel viewModel)
            {
                viewModel.ResumeTimer();
            }
            Focus(); // le clavier est actif dès l'ouverture
        }
    }
}

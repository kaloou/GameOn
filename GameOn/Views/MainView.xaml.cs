using GameOn.ViewModels;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace GameOn.Views
{
    /// <summary>
    /// Interaction logic for MainView.xaml
    /// </summary>
    public partial class MainView : Window
    {
        public MainView()
        {
            InitializeComponent();
            DataContext = new MainViewModel();
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

        // Barre de titre et bord de la fenêtre aux couleurs de l'application.
        // Un Windows trop ancien renvoie une erreur ignorée et garde sa barre habituelle.
        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            IntPtr hwnd = new WindowInteropHelper(this).Handle;

            int dark = 1, caption = 0x2C200E, border = 0x493928; // couleurs en BGR : #0E202C et #283949
            DwmSetWindowAttribute(hwnd, 20, ref dark, sizeof(int));    // DWMWA_USE_IMMERSIVE_DARK_MODE
            DwmSetWindowAttribute(hwnd, 35, ref caption, sizeof(int)); // DWMWA_CAPTION_COLOR (Windows 11)
            DwmSetWindowAttribute(hwnd, 34, ref border, sizeof(int));  // DWMWA_BORDER_COLOR (Windows 11)
        }

        // Vrai une fois la sauvegarde finale faite : la fenêtre peut alors vraiment se fermer
        private bool closeAllowed;

        private async void Window_Closing(object? sender, CancelEventArgs e)
        {
            if (closeAllowed) return;

            // On annule la fermeture le temps de sauvegarder, puis on referme
            e.Cancel = true;

            if (DataContext is MainViewModel vm)
            {
                await vm.QuitAsync();
            }

            closeAllowed = true;

            // Close() est interdit pendant l'événement Closing : on referme juste après
            _ = Dispatcher.BeginInvoke(Close);
        }

    }
}

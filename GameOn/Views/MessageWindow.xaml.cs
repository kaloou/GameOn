using System.Windows;
using System.Windows.Media.Effects;

namespace GameOn.Views
{
    public partial class MessageWindow : Window
    {
        private MessageWindow(string title, string text, string ok, string? cancel)
        {
            InitializeComponent();
            Title = TitleText.Text = title;
            BodyText.Text = text;
            OkButton.Content = ok;
            CancelButton.Content = cancel;

            if (cancel == null)
            {
                CancelButton.Visibility = Visibility.Collapsed;
                OkButton.IsCancel = true; // Échap ferme aussi un simple message
            }
        }

        private void Ok_Click(object sender, RoutedEventArgs e) => DialogResult = true;

        // Affiche un message. Avec un bouton d'annulation, renvoie vrai seulement si l'utilisateur confirme.
        public static bool Show(string title, string text, string ok = "OK", string? cancel = null)
            => ShowOver(new MessageWindow(title, text, ok, cancel)) == true;

        // Ouvre une fenêtre modale par-dessus la page, floutée et assombrie pendant ce temps
        public static bool? ShowOver(Window window)
        {
            Window main = Application.Current.MainWindow;
            var page = (UIElement)main.Content;
            window.Owner = main;

            page.Effect = new BlurEffect { Radius = 10 };
            page.Opacity = 0.5;
            try
            {
                return window.ShowDialog();
            }
            finally
            {
                page.Effect = null;
                page.Opacity = 1;
            }
        }
    }
}

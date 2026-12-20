using GameOn.Services;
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
    /// Logique d'interaction pour RegisterView.xaml
    /// </summary>
    public partial class RegisterView : UserControl
    {
        public RegisterView()
        {
            InitializeComponent();

            // Le PasswordBox ne permet pas de binding : longueur max fixée ici
            PasswordInput.MaxLength = AccountValidator.PasswordMaxLength;
            ConfirmInput.MaxLength = AccountValidator.PasswordMaxLength;

            Loaded += (_, _) =>
            {
                // Les champs sont vides à l'ouverture : on oublie aussi les mots de passe précédents
                // (seulement s'il y en a, sinon l'erreur « obligatoire » s'afficherait dès l'ouverture)
                if (DataContext is RegisterViewModel vm && (vm.Password.Length > 0 || vm.ConfirmPassword.Length > 0))
                    vm.Password = vm.ConfirmPassword = string.Empty;
                EmailBox.Focus();
            };
        }

        private void Password_PasswordChanged(object sender, RoutedEventArgs e)
        {
            if (DataContext is RegisterViewModel vm)
                vm.Password = ((PasswordBox)sender).Password;
        }

        private void Confirmation_PasswordChanged(object sender, RoutedEventArgs e)
        {
            if (DataContext is RegisterViewModel vm)
                vm.ConfirmPassword = ((PasswordBox)sender).Password;
        }

    }
}

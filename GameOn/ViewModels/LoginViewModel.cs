using GameOn.Commande;
using GameOn.Models;
using GameOn.Services;
using System;
using System.Collections.Generic;
using System.Text;
using System.Windows.Input;

namespace GameOn.ViewModels
{
    public class LoginViewModel : BaseViewModel
    {
        private readonly AuthService _auth;
        private readonly SessionService _session;
        private readonly Action _loginSucceeded;

        private string _email = string.Empty;
        private string _errorMessage = string.Empty;
        private bool _isBusy;

        public string Email
        {
            get => _email;
            set { _email = value; OnPropertyChanged(); }
        }

        // Rempli par le code-behind de la vue pour protextion du mot de passe
        public string Password { get; set; } = string.Empty;

        public string ErrorMessage
        {
            get => _errorMessage;
            private set { _errorMessage = value; OnPropertyChanged(); }
        }

        // Vrai pendant la requête à la base : empêche de cliquer deux fois
        public bool IsBusy
        {
            get => _isBusy;
            private set
            {
                _isBusy = value;
                OnPropertyChanged();
                CommandManager.InvalidateRequerySuggested(); // réévalue le CanExecute du bouton
            }
        }

        public RelaisCommande LoginCommand { get; }
        public RelaisCommande RegistrationCommand { get; }

        public LoginViewModel(AuthService auth, SessionService session,
                      Action goToRegistration, Action loginSucceeded)
        {
            _auth = auth;
            _session = session;
            _loginSucceeded = loginSucceeded;

            LoginCommand = new RelaisCommande(
                async () => await LoginAsync(),
                () => !IsBusy && !string.IsNullOrWhiteSpace(Email) && !string.IsNullOrEmpty(Password));

            RegistrationCommand = new RelaisCommande(goToRegistration);
        }

        private async Task LoginAsync()
        {
            ErrorMessage = string.Empty;

            // Format de courriel invalide : on le dit tout de suite, sans interroger la base
            string? emailError = AccountValidator.ValidateEmail(Email);
            if (emailError != null)
            {
                ErrorMessage = emailError;
                return;
            }

            IsBusy = true;

            try
            {
                Employee? employee = await _auth.LoginAsync(Email, Password);

                if (employee == null)
                {
                    ErrorMessage = "Courriel ou mot de passe incorrect.";
                    return;
                }

                _session.Open(employee);
                Email = string.Empty;
                _loginSucceeded();
            }
            catch (Exception)
            {
                // Serveur injoignable: on n'affiche pas le détail technique à l'utilisateur
                ErrorMessage = "Connexion à la base de données impossible. Réessayez plus tard.";
            }
            finally
            {
                IsBusy = false;
            }
        }
    }
}

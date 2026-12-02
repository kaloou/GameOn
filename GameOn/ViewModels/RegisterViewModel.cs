using GameOn.Commande;
using GameOn.Models;
using GameOn.Services;
using System;
using System.Collections.Generic;
using System.Text;
using System.Windows.Input;

namespace GameOn.ViewModels
{
    public class RegisterViewModel : BaseViewModel
    {
        private readonly AuthService _auth;
        private readonly SessionService _session;
        private readonly Action _registrationSucceeded;

        private string _email = string.Empty;
        private string _firstName = string.Empty;
        private string _lastName = string.Empty;
        private string _companyName = string.Empty;
        private IReadOnlyList<Department> _departments = new List<Department>();
        private Department? _selectedDepartment;
        private string _errorMessage = string.Empty;
        private bool _isBusy;

        // Mis à jour quand le champ perd le focus : on cherche alors la compagnie
        public string Email
        {
            get => _email;
            set
            {
                _email = value;
                OnPropertyChanged();
                _ = LoadCompanyAsync(value);
            }
        }

        public string FirstName
        {
            get => _firstName;
            set { _firstName = value; OnPropertyChanged(); }
        }

        public string LastName
        {
            get => _lastName;
            set { _lastName = value; OnPropertyChanged(); }
        }

        public string Password { get; set; } = string.Empty;
        public string ConfirmPassword { get; set; } = string.Empty;


        public string CompanyName
        {
            get => _companyName;
            private set { _companyName = value; OnPropertyChanged(); }
        }

        public IReadOnlyList<Department> Departments
        {
            get => _departments;
            private set { _departments = value; OnPropertyChanged(); }
        }

        public Department? SelectedDepartment
        {
            get => _selectedDepartment;
            set { _selectedDepartment = value; OnPropertyChanged(); }
        }

        public string ErrorMessage
        {
            get => _errorMessage;
            private set { _errorMessage = value; OnPropertyChanged(); }
        }

        public bool IsBusy
        {
            get => _isBusy;
            private set
            {
                _isBusy = value;
                OnPropertyChanged();
                CommandManager.InvalidateRequerySuggested();
            }
        }

        public RelaisCommande RegisterCommand { get; }
        public RelaisCommande BackCommand { get; }

        public RegisterViewModel(AuthService auth, SessionService session,
                         Action back, Action registrationSucceeded)
        {
            _auth = auth;
            _session = session;
            _registrationSucceeded = registrationSucceeded;

            RegisterCommand = new RelaisCommande(
                async () => await RegisterAsync(),
                () => !IsBusy
                      && SelectedDepartment != null
                      && !string.IsNullOrWhiteSpace(FirstName)
                      && !string.IsNullOrWhiteSpace(LastName)
                      && !string.IsNullOrEmpty(Password));

            BackCommand = new RelaisCommande(back);
        }

        private async Task LoadCompanyAsync(string email)
        {
            CompanyName = string.Empty;
            Departments = new List<Department>();
            SelectedDepartment = null;
            ErrorMessage = string.Empty;

            if (string.IsNullOrWhiteSpace(email)) return;

            try
            {
                Company? company = await _auth.FindCompanyAsync(email);

                // L'utilisateur a pu modifier le courriel pendant la recherche : on ignore l'ancien résultat
                if (email != Email) return;

                if (company == null)
                {
                    ErrorMessage = "Ce courriel n'appartient à aucune entreprise reconnue.";
                    return;
                }

                CompanyName = $"Entreprise : {company.Name}";
                Departments = company.Departments;
            }
            catch (Exception)
            {
                ErrorMessage = "Connexion à la base de données impossible. Réessayez plus tard.";
            }
        }

        private async Task RegisterAsync()
        {
            ErrorMessage = string.Empty;

            if (Password != ConfirmPassword)
            {
                ErrorMessage = "Les mots de passe ne correspondent pas.";
                return;
            }

            IsBusy = true;
            try
            {
                Employee employee = await _auth.RegisterAsync(
                    Email, FirstName, LastName, Password, SelectedDepartment!.DepartmentId);

                _session.Open(employee);
                _registrationSucceeded();
            }
            catch (InvalidOperationException ex)
            {
                // Refus prévus par AuthService (courriel déjà utilisé, mot de passe trop court...)
                ErrorMessage = ex.Message;
            }
            catch (Exception)
            {
                ErrorMessage = "Connexion à la base de données impossible. Réessayez plus tard.";
            }
            finally
            {
                IsBusy = false;
            }
        }

    }
}

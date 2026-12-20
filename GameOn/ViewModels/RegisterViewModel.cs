using GameOn.Commande;
using GameOn.Models;
using GameOn.Services;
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
        private string _password = string.Empty;
        private string _confirmPassword = string.Empty;
        private string _companyName = string.Empty;
        private IReadOnlyList<Department> _departments = new List<Department>();
        private Department? _selectedDepartment;
        private string _errorMessage = string.Empty;
        private bool _isBusy;

        // Messages d'erreur affichés sous chaque champ (vide = pas d'erreur)
        private string _emailError = string.Empty;
        private string _firstNameError = string.Empty;
        private string _lastNameError = string.Empty;
        private string _passwordError = string.Empty;
        private string _confirmPasswordError = string.Empty;

        // Mis à jour quand le champ perd le focus : on vérifie le format, puis on cherche la compagnie
        public string Email
        {
            get => _email;
            set
            {
                _email = value;
                OnPropertyChanged();

                EmailError = AccountValidator.ValidateEmail(value) ?? string.Empty;
                if (EmailError.Length == 0)
                {
                    _ = LoadCompanyAsync(value);
                }
                else
                {
                    ClearCompany(); // format invalide : inutile d'interroger la base
                }
            }
        }

        public string FirstName
        {
            get => _firstName;
            set
            {
                _firstName = value;
                OnPropertyChanged();
                FirstNameError = AccountValidator.ValidateName(value, "Le prénom") ?? string.Empty;
            }
        }

        public string LastName
        {
            get => _lastName;
            set
            {
                _lastName = value;
                OnPropertyChanged();
                LastNameError = AccountValidator.ValidateName(value, "Le nom") ?? string.Empty;
            }
        }

        // Remplis par le code-behind de la vue (le PasswordBox ne permet pas de binding)
        public string Password
        {
            get => _password;
            set
            {
                _password = value;
                PasswordError = AccountValidator.ValidatePassword(value) ?? string.Empty;
                UpdateConfirmPasswordError();
            }
        }

        public string ConfirmPassword
        {
            get => _confirmPassword;
            set
            {
                _confirmPassword = value;
                UpdateConfirmPasswordError();
            }
        }

        public string EmailError
        {
            get => _emailError;
            private set { _emailError = value; OnPropertyChanged(); }
        }

        public string FirstNameError
        {
            get => _firstNameError;
            private set { _firstNameError = value; OnPropertyChanged(); }
        }

        public string LastNameError
        {
            get => _lastNameError;
            private set { _lastNameError = value; OnPropertyChanged(); }
        }

        public string PasswordError
        {
            get => _passwordError;
            private set { _passwordError = value; OnPropertyChanged(); }
        }

        public string ConfirmPasswordError
        {
            get => _confirmPasswordError;
            private set { _confirmPasswordError = value; OnPropertyChanged(); }
        }

        // Longueurs maximales, pour bloquer la saisie dans la vue
        public int EmailMaxLength => AccountValidator.EmailMaxLength;
        public int NameMaxLength => AccountValidator.NameMaxLength;
        public int PasswordMaxLength => AccountValidator.PasswordMaxLength;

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
                () => !IsBusy && IsFormValid());

            BackCommand = new RelaisCommande(back);
        }

        // Le bouton n'est actif que si toutes les règles sont respectées
        private bool IsFormValid()
        {
            return SelectedDepartment != null
                && AccountValidator.ValidateEmail(Email) == null
                && AccountValidator.ValidateName(FirstName, "Le prénom") == null
                && AccountValidator.ValidateName(LastName, "Le nom") == null
                && AccountValidator.ValidatePassword(Password) == null
                && Password == ConfirmPassword;
        }

        // Erreur de confirmation seulement si l'utilisateur a commencé à la taper
        private void UpdateConfirmPasswordError()
        {
            if (ConfirmPassword.Length > 0 && ConfirmPassword != Password)
            {
                ConfirmPasswordError = "Les mots de passe ne correspondent pas.";
            }
            else
            {
                ConfirmPasswordError = string.Empty;
            }
        }

        private void ClearCompany()
        {
            CompanyName = string.Empty;
            Departments = new List<Department>();
            SelectedDepartment = null;
            ErrorMessage = string.Empty;
        }

        private async Task LoadCompanyAsync(string email)
        {
            ClearCompany();

            try
            {
                Company? company = await _auth.FindCompanyAsync(email);

                // L'utilisateur a pu modifier le courriel pendant la recherche : on ignore l'ancien résultat
                if (email != Email) return;

                if (company == null)
                {
                    EmailError = "Ce courriel n'appartient à aucune entreprise reconnue.";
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
                // Refus prévus par AuthService (courriel déjà utilisé, règle non respectée...)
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
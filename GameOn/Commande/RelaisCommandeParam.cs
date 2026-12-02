using System.Windows.Input;

namespace GameOn.Commande
{
    public class RelaisCommandeParam : ICommand
    {
        // Délégué pour l'exécution de la commande, avec le paramètre venant du XAML (CommandParameter)
        private readonly Action<object?> _command;

        // Délégué pour vérifier si la commande peut être exécutée, selon le paramètre
        private readonly Func<object?, bool>? _canExecute;

        public RelaisCommandeParam(Action<object?> command, Func<object?, bool>? canExecute = null)
        {
            _command = command ?? throw new ArgumentNullException(nameof(command));
            _canExecute = canExecute;
        }

        #region Implémentation de l'interface ICommand

        // WPF réévalue CanExecute automatiquement (clic, frappe, focus...)
        public event EventHandler? CanExecuteChanged
        {
            add => CommandManager.RequerySuggested += value;
            remove => CommandManager.RequerySuggested -= value;
        }

        // Méthode pour vérifier si la commande peut être exécutée
        public bool CanExecute(object? parameter) => _canExecute == null || _canExecute(parameter);

        // Méthode pour exécuter la commande
        public void Execute(object? parameter) => _command(parameter);

        #endregion
    }
}
using System.Windows.Input;

namespace GameOn.Commande
{
    public class RelaisCommande : ICommand
    {
        // Délégué pour l'exécution de la commande
        private readonly Action _command;

        // Délégué pour vérifier si la commande peut être exécutée
        private readonly Func<bool>? _canExecute;

        public RelaisCommande(Action command, Func<bool>? canExecute = null)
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
        public bool CanExecute(object? parameter) => _canExecute == null || _canExecute();

        // Méthode pour exécuter la commande
        public void Execute(object? parameter) => _command();

        #endregion
    }
}
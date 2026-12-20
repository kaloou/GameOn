using GameOn.Commande;
using GameOn.Models;
using GameOn.Services;
using System;
using System.Collections.Generic;
using System.Text;
using System.Windows.Input;

namespace GameOn.ViewModels
{
    public class AdminViewModel : BaseViewModel
    {
        private readonly AdminService adminService;
        private readonly SessionService session;
        private readonly Func<Task> refreshGames;

        private List<DepartmentGameAccess> allDepartments = new();

        public RelaisCommande SaveCommand { get; }
        public RelaisCommande CancelCommand { get; }

        public List<Company> Companies { get; private set; } = new();

        public List<Game> Games { get; private set; } = new();

        private Company? selectedCompany;

        public Company? SelectedCompany
        {
            get
            {
                return selectedCompany;
            }
            set
            {
                selectedCompany = value;
                OnPropertyChanged();

                OnPropertyChanged(nameof(Departments));

                Message = "";
                CommandManager.InvalidateRequerySuggested();
            }
        }

        public List<DepartmentGameAccess> Departments =>allDepartments.Where(d => d.CompanyId == SelectedCompany?.CompanyId).ToList();

        private bool isBusy;

        public bool IsBusy
        {
            get
            {
                return isBusy;
            }
            private set
            {
                isBusy = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsNotBusy));

                CommandManager.InvalidateRequerySuggested();
            }
        }

        public bool IsNotBusy => !IsBusy;

        private string message = "";

        public string Message
        {
            get
            {
                return message;
            }
            private set
            {
                message = value;
                OnPropertyChanged();
            }
        }

        private async Task ShowMessageAsync(string newMessage)
        {
            Message = newMessage;
            await Task.Delay(500);
        }

        public AdminViewModel(AdminService adminService, SessionService session, Func<Task> refreshGames)
        {
            this.adminService = adminService;
            this.session = session;
            this.refreshGames = refreshGames;

            SaveCommand = new RelaisCommande(async () => await SaveAsync(), () => session.IsAdmin && !IsBusy && SelectedCompany != null);

            CancelCommand = new RelaisCommande(async () => await CancelChangesAsync(), () => session.IsAdmin && !IsBusy && SelectedCompany != null);
        }

        public async Task OpenAsync()
        {
            if (!session.IsAdmin || IsBusy)
            {
                return;
            }

            IsBusy = true;
            Message = "Chargement des autorisations...";

            try
            {
                var data = await adminService.LoadAsync();

                if (session.IsAdmin)
                {
                    Companies = data.Companies;
                    Games = data.Games;
                    allDepartments = data.Departments;

                    OnPropertyChanged(nameof(Companies));
                    OnPropertyChanged(nameof(Games));

                    SelectedCompany = Companies.FirstOrDefault();

                    Message = Companies.Count == 0 ? "Aucune entreprise disponible !" : "";
                }
            }
            catch (Exception ex)
            {
                Companies = new();
                Games = new();
                allDepartments = new();

                OnPropertyChanged(nameof(Companies));
                OnPropertyChanged(nameof(Games));

                SelectedCompany = null;

                Message = "Impossible de charger les autorisations !";

                System.Diagnostics.Debug.WriteLine(ex);
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task SaveAsync()
        {
            if (session.IsAdmin && !IsBusy && SelectedCompany != null)
            {
                IsBusy = true;

                try
                {
                    var accesses = Departments.SelectMany(d => d.Games).Where(a => a.IsModified).ToList();

                    if (accesses.Count == 0)
                    {
                        await ShowMessageAsync("Aucune modification à enregistrer !");
                        return;
                    }

                    int count = await adminService.SaveAccessAsync(SelectedCompany.CompanyId, accesses);

                    foreach (var access in accesses)
                    {
                        access.AcceptChanges();
                    }

                    await ShowMessageAsync($"{count} autorisation(s) enregistrée(s) !");

                    await refreshGames();
                }
                catch (Exception ex)
                {
                    await ShowMessageAsync("Impossible d'enregistrer les autorisations !");

                    System.Diagnostics.Debug.WriteLine(ex);
                }
                finally
                {
                    IsBusy = false;
                }
            }
        }

        private async Task CancelChangesAsync()
        {
            if (session.IsAdmin && !IsBusy && SelectedCompany != null)
            {
                IsBusy = true;

                try
                {
                    bool hasChanges = Departments.SelectMany(d => d.Games).Any(a => a.IsModified);

                    if (!hasChanges)
                    {
                        await ShowMessageAsync("Aucune modification à annuler !");
                        return;
                    }

                    allDepartments = allDepartments.Select(department => department.CompanyId == SelectedCompany.CompanyId ? new DepartmentGameAccess(
                        department.DepartmentId, department.CompanyId, department.DepartmentName, department.Games.Select(game => new GameAccess(
                            game.DepartmentId, game.GameId, game.GameName, game.IsAllowedByDefault)).ToList()) : department
                    ).ToList();

                    OnPropertyChanged(nameof(Departments));

                    await ShowMessageAsync("Modifications annulées !");
                }
                finally
                {
                    IsBusy = false;
                }
            }
        }
    }
}

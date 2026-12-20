using GameOn.ViewModels;
using GameOn.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameOn.Services
{
    public class SessionService : BaseViewModel
    {

        private Employee? _user;

        public Employee? User
        {
            get => _user;
            private set
            {
                _user = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsLoggedIn));
                OnPropertyChanged(nameof(IsLoggedOut));
                OnPropertyChanged(nameof(DisplayName));
                OnPropertyChanged(nameof(Initials));
                OnPropertyChanged(nameof(IsAdmin));
            }
        }

        public bool IsLoggedIn => User != null;
        public bool IsLoggedOut => User == null;
        public string DisplayName => User == null ? "" : $"{User.Firstname} {User.Lastname}";
        public string Initials => $"{User?.Firstname.FirstOrDefault()}{User?.Lastname.FirstOrDefault()}".ToUpper();
        public bool IsAdmin => User?.Role == Role.ADMIN;

        public void Open(Employee employee) => User = employee;
        public void Close() => User = null;
    }
}

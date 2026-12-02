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
            }
        }

        public bool IsLoggedIn => User != null;
        public bool IsLoggedOut => User == null;
        public string DisplayName => User == null ? "" : $"{User.Firstname} {User.Lastname}";

        public void Open(Employee employee) => User = employee;
        public void Close() => User = null;
    }
}

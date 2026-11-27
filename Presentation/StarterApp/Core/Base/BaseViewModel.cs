using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace StarterApp.Core.Base
{
    public partial class BaseViewModel : ObservableValidator
    {
        [ObservableProperty]
        public bool isBusy;

        [ObservableProperty]
        private string title = string.Empty;

        [ObservableProperty]
        private string errorMessage = string.Empty;

        //Error messags for custom validation
        [ObservableProperty]
        Dictionary<string, string> errors = new();

        [RelayCommand]
        public void Close()
        {
            Shell.Current.GoToAsync("..");
        }
    }
}

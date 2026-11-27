using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using StarterKit.Shared.Models.Auth.Requests;
using StarterApp.Common.Helpers;
using StarterApp.Core.Base;
using StarterApp.Features.Auth.Interfaces;
using StarterApp.Features.Auth.Validators;

namespace StarterApp.Features.Auth.ViewModels
{
    [QueryProperty(nameof(Email), "Email")]
    [QueryProperty(nameof(Code), "Code")]
    public partial class ResetPasswordViewModel(IAuthService authService) : BaseViewModel
    {
        [ObservableProperty]
        private string email = string.Empty;

        [ObservableProperty]
        private string code = string.Empty;

        [ObservableProperty]
        private string password = string.Empty;

        [ObservableProperty]
        private string newPassword = string.Empty;

        [RelayCommand]
        async Task ResetAsync()
        {
            var validator = new ResetPasswordValidator();
            var validationResult = await validator.ValidateAsync(this);

            if (!validationResult.IsValid)
            {
                Errors = validationResult.Errors.GroupBy(error => error.PropertyName).ToDictionary(group => group.Key, group => string.Join(Environment.NewLine, group.Select(error => error.ErrorMessage).Distinct()));
                return;
            }

            Errors = new Dictionary<string, string>();

            if (IsBusy) return;

            try
            {
                IsBusy = true;
                ErrorMessage = string.Empty;

                var result = await authService.ResetPasswordAsync(new ResetPasswordRequest
                {
                    Email = Email,
                    Code = Code,
                    NewPassword = NewPassword
                });

                if (!result.IsSuccess)
                {
                    Errors = result.Errors.ToDictionary(entry => entry.Key == "NewPassword" ? nameof(Password) : entry.Key,
                        entry => entry.Value, StringComparer.OrdinalIgnoreCase);
                    ErrorMessage = result.ErrorMessage;
                    await SnackbarHelper.ShowErrorAsync(result.ErrorMessage);
                    return;
                }

                await SnackbarHelper.ShowSuccessAsync("Password updated successfully!");
                await Task.Delay(800);

                Password = string.Empty;
                NewPassword = string.Empty;
                Code = string.Empty;
                await Shell.Current.GoToAsync("//MainPage");
            }
            finally
            {
                IsBusy = false;
            }
        }
    }
}

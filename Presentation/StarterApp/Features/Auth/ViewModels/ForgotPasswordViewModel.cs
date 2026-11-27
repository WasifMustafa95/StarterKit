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
using StarterApp.Features.Auth.Views;

namespace StarterApp.Features.Auth.ViewModels
{
    public partial class ForgotPasswordViewModel(IAuthService authService) : BaseViewModel
    {
        [ObservableProperty]
        private string email = string.Empty;

        [RelayCommand]
        async Task Send()
        {
            var validator = new ForgotPasswordValidator();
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

                var result = await authService.ForgotPasswordAsync(new ForgotPasswordRequest
                {
                    Email = Email
                });

                if (!result.IsSuccess)
                {
                    Errors = new Dictionary<string, string>(result.Errors, StringComparer.OrdinalIgnoreCase);
                    ErrorMessage = result.ErrorMessage;
                    if (Errors.Count == 0)
                        await SnackbarHelper.ShowErrorAsync(result.ErrorMessage);
                    return;
                }

                await SnackbarHelper.ShowSuccessAsync("If your email is registered, you will receive a code.");
                await Task.Delay(800);

                var navigationParameter = new Dictionary<string, object>
                {
                    { "Email", Email }
                };
                await Shell.Current.GoToAsync(nameof(VerifyCodePage), navigationParameter);
            }
            finally
            {
                IsBusy = false;
            }
        }
    }
}

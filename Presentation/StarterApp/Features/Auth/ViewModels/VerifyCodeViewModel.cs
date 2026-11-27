using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.NetworkInformation;
using System.Text;
using System.Threading.Tasks;
using StarterKit.Shared.Models.Auth.Requests;
using StarterApp.Common.Helpers;
using StarterApp.Core.Base;
using StarterApp.Features.Auth.Interfaces;

namespace StarterApp.Features.Auth.ViewModels
{
    [QueryProperty(nameof(Email), "Email")]
    public partial class VerifyCodeViewModel :  BaseViewModel
    {
        private readonly IAuthService AuthService;

        [ObservableProperty]
        private string email = string.Empty;

        [ObservableProperty]
        private string code = string.Empty;

        [ObservableProperty]
        private bool isComplete = false;

        //Resend logic
        private CancellationTokenSource? _cts;

        [ObservableProperty]
        private bool canResend = true;

        [ObservableProperty]
        private int secondsRemaining = 0;

        public string ResendText =>
            CanResend ? "Resend Code" : $"Resend in {SecondsRemaining}s";

        public bool CanContinue => !string.IsNullOrWhiteSpace(Code) && Code.Length == 6;

        partial void OnCodeChanged(string value)
        {
            OnPropertyChanged(nameof(CanContinue));
        }

        partial void OnCanResendChanged(bool value)
        {
            OnPropertyChanged(nameof(ResendText));
        }

        partial void OnSecondsRemainingChanged(int oldValue, int newValue)
        {
            OnPropertyChanged(nameof(ResendText));
        }

        public VerifyCodeViewModel(IAuthService authService)
        {
            AuthService = authService;
            StartTimer(60);
        }

        [RelayCommand]
        async Task Resend()
        {
            if (!CanResend)
                return;

            var result = await AuthService.ForgotPasswordAsync(new ForgotPasswordRequest
            {
                Email = Email
            });

            if (!result.IsSuccess)
            {
                ErrorMessage = result.ErrorMessage;
                return;
            }

            await SnackbarHelper.ShowSuccessAsync("If your email is registered, you will receive a code.");

            StartTimer(60);
        }

        private async void StartTimer(int seconds)
        {
            _cts?.Cancel();
            _cts = new CancellationTokenSource();

            CanResend = false;
            SecondsRemaining = seconds;

            try
            {
                while (SecondsRemaining > 0)
                {
                    await Task.Delay(1000, _cts.Token);
                    SecondsRemaining--;
                }
            }
            catch (TaskCanceledException)
            {
                return;
            }

            CanResend = true;
        }

        [RelayCommand]
        async Task Continue()
        {
            if (IsBusy) return;

            try
            {
                IsBusy = true;
                ErrorMessage = string.Empty;

                var result = await AuthService.VerifyResetCodeAsync(new VerifyResetCodeRequest
                {
                    Email = Email,
                    Code = Code
                });

                if (!result.IsSuccess)
                {
                    ErrorMessage = result.ErrorMessage;
                    await SnackbarHelper.ShowErrorAsync(result.ErrorMessage);
                    return;
                }

                var navigationParameter = new Dictionary<string, object>
                {
                    { "Email", Email },
                    { "Code", Code }
                };
                await Shell.Current.GoToAsync("ResetPasswordPage", navigationParameter);
            }
            finally
            {
                IsBusy = false;
            }
        }

        [RelayCommand]
        void PinComplete()
        {
            IsComplete = true;
        }
    }
}

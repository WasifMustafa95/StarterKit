using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Core;
using CommunityToolkit.Maui.Views;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FluentValidation;
using Shared.Models.UserDevice;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;
using StarterKit.Shared.Models.Auth.Requests;
using StarterApp.Common.Helpers;
using StarterApp.Core.Base;
using StarterApp.Core.Interfaces;
using StarterApp.Features.Auth.Interfaces;
using StarterApp.Features.Auth.Validators;
using StarterApp.Common.Constants;

namespace StarterApp.Features.Auth.ViewModels
{
    public partial class AuthenticationViewModel(IAuthService authService, 
                                                 IUserDeviceService userDeviceService,
                                                 ISecureStorageService secureStorageService) : BaseViewModel
    {
        //Toggle between login and register
        [ObservableProperty]
        private bool isRegister = false;

        //Login logic
        [ObservableProperty]
        [Required(ErrorMessage = "Username or Email is required")]
        private string loginUsernameOrEmail = string.Empty;

        [ObservableProperty]
        [Required(ErrorMessage = "Password is required")]
        private string loginPassword = string.Empty;

        //Error messags for login custom validation
        [ObservableProperty] 
        Dictionary<string, string> loginErrors = new();

        [RelayCommand]
        void ReturnToLogin()
        {
            IsRegister = false;
        }

        [RelayCommand]
        async Task Login()
        {
            var validator = new LoginValidator();
            var validationResult = await validator.ValidateAsync(this);

            if (!validationResult.IsValid)
            {
                LoginErrors = validationResult.Errors.GroupBy(error => error.PropertyName).ToDictionary(group => group.Key, group => string.Join(Environment.NewLine, group.Select(error => error.ErrorMessage).Distinct()));
                return;
            }

            LoginErrors = new Dictionary<string, string>();

            if (IsBusy) return;

            try
            {
                IsBusy = true;
                ErrorMessage = string.Empty;

                var request = new LoginUserRequest
                {
                    UsernameOrEmail = LoginUsernameOrEmail,
                    Password = LoginPassword
                };

                var result = await authService.LoginAsync(request);

                if (!result.IsSuccess)
                {
                    LoginErrors = result.Errors.ToDictionary(entry => entry.Key switch
                    {
                        "UsernameOrEmail" => nameof(LoginUsernameOrEmail),
                        "Password" => nameof(LoginPassword),
                        _ => entry.Key
                    }, entry => entry.Value, StringComparer.OrdinalIgnoreCase);
                    ErrorMessage = result.ErrorMessage;
                    if (LoginErrors.Count == 0)
                        await SnackbarHelper.ShowErrorAsync(result.ErrorMessage);
                    return;
                }

                LoginPassword = string.Empty;

                await RegisterUserDeviceAsync();

                // Navigate to main app page
                await Shell.Current.GoToAsync("//MainTabs");
            }
            finally
            {
                IsBusy = false;
            }
        }

        //Register logic
        [ObservableProperty]
        [Required(ErrorMessage = "Username is required")]
        private string username = string.Empty;
        
        [ObservableProperty] 
        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Invalid email address")]
        private string email = string.Empty;
        
        [ObservableProperty]
        [Required(ErrorMessage = "Password is required")]
        [MinLength(12, ErrorMessage = "Password must contain at least 12 characters.")]
        [NotifyDataErrorInfo]
        private string password = string.Empty;

        [ObservableProperty]
        [Required(ErrorMessage = "Confirm password is required")]
        [NotifyDataErrorInfo]
        [property: Compare(nameof(Password), ErrorMessage = "Passwords must match")]
        private string confirmPassword = string.Empty;

        //Error messages for register custom validation
        [ObservableProperty]
        Dictionary<string, string> registerErrors = new();

        [RelayCommand]
        void ReturnToRegister()
        {
            IsRegister = true;
        }

        [RelayCommand]
        async Task Register()
        {
            var validator = new RegisterValidator();
            var validationResult = await validator.ValidateAsync(this);

            if (!validationResult.IsValid)
            {
                RegisterErrors = validationResult.Errors.GroupBy(error => error.PropertyName).ToDictionary(group => group.Key, group => string.Join(Environment.NewLine, group.Select(error => error.ErrorMessage).Distinct()));
                return;
            }

            RegisterErrors = new Dictionary<string, string>();

            if (IsBusy) return;

            try
            {
                IsBusy = true;
                ErrorMessage = string.Empty;

                var userDto = new RegisterUserRequest
                {
                    Username = Username,
                    Email = Email,
                    Password = Password
                };

                var result = await authService.RegisterAsync(userDto);

                if (!result.IsSuccess)
                {
                    RegisterErrors = new Dictionary<string, string>(result.Errors, StringComparer.OrdinalIgnoreCase);
                    ErrorMessage = result.Errors.Count == 0 ? result.ErrorMessage : string.Empty;

                    if (result.Errors.Count == 0)
                    {
                        await SnackbarHelper.ShowErrorAsync(result.ErrorMessage);
                    }
                    //await SnackbarHelper.ShowErrorAsync("Registration failed. Please try again.");
                    return;
                }

                await SnackbarHelper.ShowSuccessAsync("Account created successfully!");
                await Task.Delay(800);

                IsRegister = false;
                Password = string.Empty;
                ConfirmPassword = string.Empty;
            }
            finally
            {
                IsBusy = false;
            }
        }

        //Forgot Password
        [RelayCommand]
        async Task ForgotPassword()
        {
            await Shell.Current.GoToAsync("ForgotPasswordPage");
        }

        private async Task RegisterUserDeviceAsync()
        {
            var installationId = await secureStorageService.GetAsync(GlobalConstants.InstallationId);

            var request = new RegisterUserDeviceRequest
            {
                DeviceToken = string.Empty, // Need to implement this
                Platform = DeviceInfo.Platform == Microsoft.Maui.Devices.DevicePlatform.Android
                            ? Shared.Enums.DevicePlatform.Android
                            : Shared.Enums.DevicePlatform.iOS,
                DeviceId = installationId,
                DeviceName = DeviceInfo.Name,
                AppVersion = AppInfo.Current.VersionString
            };

            await userDeviceService.RegisterDeviceAsync(request);
        }

    }
}

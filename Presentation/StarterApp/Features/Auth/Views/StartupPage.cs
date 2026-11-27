using Microsoft.Extensions.Logging;
using StarterApp.Common.Constants;
using StarterApp.Core.Interfaces;
using StarterApp.Features.Auth.Interfaces;
using StarterKit.Shared.Models.Auth.Responses;

namespace StarterApp.Features.Auth.Views
{
    public sealed class StartupPage : ContentPage
    {
        private readonly IAuthService _authService;
        private readonly ISecureStorageService _storage;
        private readonly ISessionExpirationService _expiration;
        private readonly ILogger<StartupPage> _logger;
        private readonly Label _message = new() { Text = "Restoring your session…", HorizontalTextAlignment = TextAlignment.Center };
        private readonly ActivityIndicator _activity = new() { IsRunning = true, Color = Color.FromArgb("#6C4DFF") };
        private readonly Button _retry = new() { Text = "Retry", IsVisible = false };
        private bool _running;
        private bool _completed;

        public StartupPage(IAuthService authService, ISecureStorageService storage, ISessionExpirationService expiration, ILogger<StartupPage> logger)
        {
            _authService = authService;
            _storage = storage;
            _expiration = expiration;
            _logger = logger;
            BackgroundColor = Color.FromArgb("#FAFAFD");
            Content = new VerticalStackLayout
            {
                Padding = new Thickness(32), Spacing = 20, VerticalOptions = LayoutOptions.Center,
                Children =
                {
                    new Label { Text = "StarterApp", FontSize = 30, FontAttributes = FontAttributes.Bold, HorizontalTextAlignment = TextAlignment.Center },
                    _activity, _message, _retry
                }
            };
            _retry.Clicked += async (_, _) => await RestoreAsync();
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await RestoreAsync();
        }

        private async Task RestoreAsync()
        {
            if (_running || _completed)
                return;
            _running = true;
            _activity.IsRunning = true;
            _retry.IsVisible = false;
            _message.Text = "Restoring your session…";
            try
            {
                var session = await _storage.GetAsync<UserResponse>(GlobalConstants.UserSession);
                if (session is null)
                {
                    await Shell.Current.GoToAsync("//MainPage");
                    _completed = true;
                    return;
                }

                var result = await _authService.RefreshTokensAsync(session.AccessToken);
                if (result.IsSuccess)
                {
                    await Shell.Current.GoToAsync("//MainTabs");
                    _completed = true;
                }
                else if (result.RequiresLogin)
                {
                    await _expiration.ExpireSessionAsync(expectedSessionId: session.SessionId);
                    _completed = true;
                }
                else
                {
                    _message.Text = result.ErrorMessage + " Your saved session is still available.";
                    _retry.IsVisible = true;
                }
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Session restoration failed.");
                _message.Text = "Unable to restore your session. Please try again.";
                _retry.IsVisible = true;
            }
            finally
            {
                _running = false;
                _activity.IsRunning = false;
            }
        }
    }
}

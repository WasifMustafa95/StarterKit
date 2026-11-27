using StarterApp.Common.Constants;
using StarterApp.Core.Interfaces;
using StarterApp.Features.Auth.Interfaces;
using StarterKit.Shared.Models.Auth.Responses;

namespace StarterApp.Features.Dashboard.Views;

public partial class DashboardPage : ContentPage
{
    private readonly IAuthService _authService;
    private readonly ISecureStorageService _storage;

    public DashboardPage(IAuthService authService, ISecureStorageService storage)
    {
        InitializeComponent();
        _authService = authService;
        _storage = storage;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        try
        {
            var session = await _storage.GetAsync<UserResponse>(GlobalConstants.UserSession);
            AccountName.Text = session?.UserName ?? "Your account";
        }
        catch
        {
            AccountName.Text = "Your account";
        }
    }

    private async void OnSignOutClicked(object? sender, EventArgs e)
    {
        if (!SignOutButton.IsEnabled)
            return;
        SignOutButton.IsEnabled = false;
        try
        {
            var result = await _authService.LogoutAsync();
            if (!result.IsSuccess)
            {
                await DisplayAlertAsync("Unable to sign out", result.ErrorMessage, "OK");
                return;
            }
            await Shell.Current.GoToAsync("//MainPage");
        }
        catch
        {
            await DisplayAlertAsync("Unable to sign out", "Please try again.", "OK");
        }
        finally { SignOutButton.IsEnabled = true; }
    }
}

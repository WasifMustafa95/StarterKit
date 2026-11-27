using StarterApp.Features.Auth.ViewModels;

namespace StarterApp.Features.Auth.Views;

public partial class AuthenticationPage : ContentPage
{
	public AuthenticationPage(AuthenticationViewModel authenticationViewModel)
	{
		InitializeComponent();

		BindingContext = authenticationViewModel;
    }
}
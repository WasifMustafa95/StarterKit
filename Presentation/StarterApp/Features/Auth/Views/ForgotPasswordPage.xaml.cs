using StarterApp.Features.Auth.ViewModels;

namespace StarterApp.Features.Auth.Views;

public partial class ForgotPasswordPage : ContentPage
{
	public ForgotPasswordPage(ForgotPasswordViewModel forgotPasswordViewModel)
	{
		InitializeComponent();

		BindingContext = forgotPasswordViewModel;
	}
}
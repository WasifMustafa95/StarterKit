using StarterApp.Features.Auth.ViewModels;

namespace StarterApp.Features.Auth.Views;

public partial class ResetPasswordPage : ContentPage
{
	public ResetPasswordPage(ResetPasswordViewModel resetPasswordViewModel)
	{
		InitializeComponent();

		BindingContext = resetPasswordViewModel;
	}
}
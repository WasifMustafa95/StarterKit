using StarterApp.Features.Auth.ViewModels;

namespace StarterApp.Features.Auth.Views;

public partial class VerifyCodePage : ContentPage
{
	public VerifyCodePage(VerifyCodeViewModel verifyCodeViewModel)
	{
		InitializeComponent();

		BindingContext = verifyCodeViewModel;
	}
}
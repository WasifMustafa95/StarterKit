using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Core;
using FluentValidation;
using Microsoft.Extensions.Logging;
using PINView.Maui;
using SkiaSharp.Views.Maui.Controls.Hosting;
using StarterApp.Core.Http;
using StarterApp.Core.Interfaces;
using StarterApp.Core.Services;
using StarterApp.Features.Auth.Interfaces;
using StarterApp.Features.Auth.Services;
using StarterApp.Features.Auth.ViewModels;
using StarterApp.Features.Auth.Views;
using StarterApp.Features.Dashboard.Views;

namespace StarterApp
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .UseMauiCommunityToolkitCore()
                .UseMauiCommunityToolkit()
                .UsePinView()
                .UseSkiaSharp()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                    fonts.AddFont("Font Awesome 7 Free-Regular-400.otf", "FontAwesomeRegular");
                    fonts.AddFont("Font Awesome 7 Free-Solid-900.otf", "FontAwesomeSolid");
                    fonts.AddFont("Inter-Regular.ttf", "InterRegular");
                    fonts.AddFont("Inter-Medium.ttf", "InterMedium");
                    fonts.AddFont("Poppins-Medium.ttf", "PoppinsMedium");
                    fonts.AddFont("Poppins-Bold.ttf", "PoppinsBold");
                    fonts.AddFont("Poppins-SemiBold.ttf", "PoppinsSemibold");
                });

            // Remove Entry Underline for Android
            Microsoft.Maui.Handlers.EntryHandler.Mapper.AppendToMapping("NoUnderline", (handler, view) =>
            {
#if ANDROID
                // Sets the background tint to transparent to hide the underline
                handler.PlatformView.BackgroundTintList = Android.Content.Res.ColorStateList.ValueOf(Android.Graphics.Color.Transparent);
#endif
            });

            // Remove Picker Underline for Android
            Microsoft.Maui.Handlers.PickerHandler.Mapper.AppendToMapping("NoUnderline", (handler, view) =>
            {
#if ANDROID
                // Sets the background tint to transparent to hide the underline
                handler.PlatformView.BackgroundTintList = Android.Content.Res.ColorStateList.ValueOf(Android.Graphics.Color.Transparent);
#endif
            });

            builder.Services.AddValidatorsFromAssemblyContaining<App>();
            //Services
            builder.Services.AddSingleton<ISecureStorageService, SecureStorageService>();
            builder.Services.AddSingleton<ISessionExpirationService, SessionExpirationService>();
            builder.Services.AddTransient<IAuthService, AuthService>();
            builder.Services.AddTransient<IUserDeviceService, UserDeviceService>();

            //Auth
            builder.Services.AddTransient<AuthenticationViewModel>();
            builder.Services.AddTransient<ForgotPasswordViewModel>();
            builder.Services.AddTransient<VerifyCodeViewModel>();
            builder.Services.AddTransient<ResetPasswordViewModel>();
            builder.Services.AddTransient<StartupPage>();
            builder.Services.AddTransient<AuthenticationPage>();
            builder.Services.AddTransient<ForgotPasswordPage>();
            builder.Services.AddTransient<VerifyCodePage>();
            builder.Services.AddTransient<ResetPasswordPage>();
            builder.Services.AddTransient<DashboardPage>();

            builder.Services.AddTransient<AuthHeaderHandler>();
            builder.Services.AddTransient<RefreshTokenHandler>();

            //Uses for Authorization and Refresh Token handling
            builder.Services.AddHttpClient<ApiClient>(client =>
            {
                client.BaseAddress = new Uri("http://localhost:5272");
                client.Timeout = TimeSpan.FromSeconds(30);
            })
            .AddHttpMessageHandler<AuthHeaderHandler>()
            .AddHttpMessageHandler<RefreshTokenHandler>();

            // Used without Authorization and Refresh Token handling, for example for login and token refresh endpoints
            builder.Services.AddHttpClient<NoAuthApiClient>(client =>
            {
                client.BaseAddress = new Uri("http://localhost:5272");
                client.Timeout = TimeSpan.FromSeconds(30);
            });

#if DEBUG
            builder.Logging.AddDebug();
#endif

            return builder.Build();
        }
    }
}

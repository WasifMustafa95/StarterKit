using CommunityToolkit.Maui.Alerts;
using CommunityToolkit.Maui.Core;

namespace StarterApp.Common.Helpers
{
    public static class SnackbarHelper
    {
        private static readonly Color SuccessColor = Color.FromArgb("#4CAF50");   // Green
        private static readonly Color ErrorColor = Color.FromArgb("#F44336");     // Red
        private static readonly Color InfoColor = Color.FromArgb("#2196F3");      // Blue

        /// <summary>
        /// Show a simple success snackbar (most common for "Account created successfully")
        /// </summary>
        public static async Task ShowSuccessAsync(string message, int durationSeconds = 5)
        {
            await ShowSnackbarAsync(message, SuccessColor, durationSeconds);
        }

        /// <summary>
        /// Show an error snackbar
        /// </summary>
        public static async Task ShowErrorAsync(string message, int durationSeconds = 5)
        {
            await ShowSnackbarAsync(message, ErrorColor, durationSeconds);
        }

        /// <summary>
        /// Show an info snackbar
        /// </summary>
        public static async Task ShowInfoAsync(string message, int durationSeconds = 5)
        {
            await ShowSnackbarAsync(message, InfoColor, durationSeconds);
        }

        /// <summary>
        /// Core method - You can also call this directly if needed
        /// </summary>
        private static async Task ShowSnackbarAsync(string message, Color backgroundColor, int durationSeconds)
        {
            SnackbarOptions snackbarOptions = new SnackbarOptions();
            snackbarOptions.BackgroundColor = backgroundColor;
            snackbarOptions.TextColor = Colors.White;

            var snackbar = Snackbar.Make(
                message: message,
                duration: TimeSpan.FromSeconds(durationSeconds),
                visualOptions: snackbarOptions);

            await snackbar.Show();
        }
    }
}

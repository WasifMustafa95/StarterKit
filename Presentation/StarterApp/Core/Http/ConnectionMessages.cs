using Microsoft.Maui.Networking;

namespace StarterApp.Core.Http
{
    internal static class ConnectionMessages
    {
        public const string Offline = "No internet connection. Check your connection and try again.";

        public static bool IsOffline => Connectivity.Current.NetworkAccess is NetworkAccess.None or NetworkAccess.Local or NetworkAccess.ConstrainedInternet;

        public static string Unreachable => IsOffline ? Offline : "Unable to connect to the server. Please try again.";
    }
}

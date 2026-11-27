namespace StarterAPI.Configuration
{
    public sealed class ReverseProxySettings
    {
        public bool Enabled { get; set; }
        public int ForwardLimit { get; set; } = 1;
        public string[] KnownProxies { get; set; } = [];
    }
}

namespace StarterAPI.Configuration
{
    public sealed class RateLimitingSettings
    {
        public const string SectionName = "RateLimiting";

        public RateLimitRule Login { get; set; } = new()
        {
            PermitLimit = 5,
            WindowMinutes = 1
        };

        public RateLimitRule Registration { get; set; } = new()
        {
            PermitLimit = 3,
            WindowMinutes = 15
        };

        public RateLimitRule ForgotPassword { get; set; } = new()
        {
            PermitLimit = 3,
            WindowMinutes = 15
        };

        public RateLimitRule VerifyResetCode { get; set; } = new()
        {
            PermitLimit = 5,
            WindowMinutes = 10
        };

        public RateLimitRule ResetPassword { get; set; } = new()
        {
            PermitLimit = 5,
            WindowMinutes = 10
        };

        public RateLimitRule RefreshToken { get; set; } = new()
        {
            PermitLimit = 20,
            WindowMinutes = 1
        };

        public RateLimitRule AnonymousApi { get; set; } = new()
        {
            PermitLimit = 60,
            WindowMinutes = 1
        };

        public RateLimitRule AuthenticatedApi { get; set; } = new()
        {
            PermitLimit = 100,
            WindowMinutes = 1
        };
    }

    public sealed class RateLimitRule
    {
        public int PermitLimit { get; set; }

        public int WindowMinutes { get; set; }
    }
}

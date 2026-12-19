using OAuthAndIdentity.Options;

namespace OAuthAndIdentity.Extensions
{
    public static class OptionsExtensions
    {
        public static IServiceCollection AddValidatedOptions(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddOptions<MicrosoftOidc>()
                .Bind(configuration.GetSection("Microsoft"))
                .Validate(option => !string.IsNullOrWhiteSpace(option.Authority), "Authority is required")
                .Validate(option => !string.IsNullOrWhiteSpace(option.ClientSecret), "ClientSecret is required")
                .Validate(option => !string.IsNullOrWhiteSpace(option.ClientId), "ClientId is required")
                .ValidateOnStart();

            services.AddOptions<GoogleOidc>()
                .Bind(configuration.GetSection("Google"))
                .Validate(option => !string.IsNullOrWhiteSpace(option.Authority), "Authority is required")
                .Validate(option => !string.IsNullOrWhiteSpace(option.ClientSecret), "ClientSecret is required")
                .Validate(option => !string.IsNullOrWhiteSpace(option.ClientId), "ClientId is required")
                .ValidateOnStart();

            services.AddOptions<SmtpOptions>()
                .Bind(configuration.GetSection("Smtp"))
                .Validate(option => !string.IsNullOrWhiteSpace(option.Email), "Email is required")
                .Validate(option => !string.IsNullOrWhiteSpace(option.Secrets), "Secrets is required")
                .Validate(option => !string.IsNullOrWhiteSpace(option.Host), "Host is required")
                .Validate(option => option.Port > 0, "Port is invalid")
                .ValidateOnStart();

            services.AddOptions<RateLimitOptions>()
                .Bind(configuration.GetSection("RateLimit"))
                .Validate(option => option.PermitLimit > 0, "Invalid Permit Limit")
                .Validate(option => option.WindowSeconds > 0, "Invalid WindowSeconds")
                .ValidateOnStart();

            return services;
        }
    }
}

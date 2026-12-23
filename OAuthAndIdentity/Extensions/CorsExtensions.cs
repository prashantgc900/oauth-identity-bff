namespace OAuthAndIdentity.Extensions
{
    public static class CorsExtensions
    {
        public static IServiceCollection AddFrontEndCors(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddCors(options =>
            {
                options.AddPolicy("Frontend", policy =>
                {
                    policy
                    .AllowAnyHeader()
                    .AllowAnyMethod()
                    .WithOrigins(configuration["EndPoints:BaseUrl"] ?? "",
                    configuration["EndPoints:FrontEndUrl"] ?? "")
                    .AllowCredentials();
                });
            });
            return services;
        }
    }
}

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OAuthAndIdentity.Data;
using OAuthAndIdentity.Services;
using OAuthIdentity.Tests.Fakes;
using Testcontainers.MsSql;

namespace OAuthIdentity.Tests.Fixtures
{
    public class CustomWebFactory : WebApplicationFactory<Program>, IAsyncLifetime
    {
        private readonly MsSqlContainer container = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest")
            .WithDatabase("OAuthIdentityTestDb")
            .Build();
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            ConfigureSettings(builder);

            builder.ConfigureServices(services =>
            {
                var descriptors = services
                .Where(d => d.ServiceType == typeof(ApplicationDbContext) || d.ServiceType == typeof(DbContextOptions<ApplicationDbContext>))
                .ToList();

                foreach (var descriptor in descriptors)
                {
                    services.Remove(descriptor);
                }

                services.AddDbContext<ApplicationDbContext>(options =>
                {
                    options.UseSqlServer(container.GetConnectionString());
                });
            });

            builder.ConfigureTestServices(services =>
            {
                var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(IEmailService));

                if (descriptor is not null)
                {
                    services.Remove(descriptor);
                }

                services.AddSingleton<FakeEmailService>();
                services.AddSingleton<IEmailService>(sp => sp.GetRequiredService<FakeEmailService>());
            });
        }

        public async ValueTask InitializeAsync()
        {
            await container.StartAsync();
            
            var connectionString = container.GetConnectionString();
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseSqlServer(connectionString)
                .Options;

            await using (var context = new ApplicationDbContext(options))
            {
                await context.Database.MigrateAsync();
            }
        }

        public override async ValueTask DisposeAsync()
        {
            try
            {
                await base.DisposeAsync();
            }
            finally
            {
                await container.DisposeAsync();
            }
        }

        private void ConfigureSettings(IWebHostBuilder builder)
        {
            builder.UseSetting("Microsoft:Authority", "https://login.microsoftonline.com/consumers/v2.0");
            builder.UseSetting("Microsoft:ClientSecret", "testClientSecret");
            builder.UseSetting("Microsoft:ClientId", "testClientId");

            builder.UseSetting("Google:Authority", "https://accounts.google.com");
            builder.UseSetting("Google:ClientSecret", "testClientSecret");
            builder.UseSetting("Google:ClientId", "testClientId");

            builder.UseSetting("Smtp:Email", "test@gmail.com");
            builder.UseSetting("Smtp:Secrets", "testSecret");
            builder.UseSetting("Smtp:Port", "587");
            builder.UseSetting("Smtp:Host", "smtp.gmail.com");

            builder.UseSetting("EndPoints:BaseUrl", "https://localhost");
            builder.UseSetting("EndPoints:FrontEndUrl", "https://localhost");
            builder.UseSetting("ConnectionStrings:DefaultConnection", "Server=unused;Database=unused;Trusted_Connection=True;");
            builder.UseSetting("RateLimit:PermitLimit", "50");
            builder.UseSetting("RateLimit:WindowSeconds", "10");
        }
    }
}

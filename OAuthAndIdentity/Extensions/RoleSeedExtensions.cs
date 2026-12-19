using Microsoft.AspNetCore.Identity;

namespace OAuthAndIdentity.Extensions
{
    public static class RoleSeedExtensions
    {
        public static async Task SeedRolesAsync(this WebApplication app)
        {
            using (var scope = app.Services.CreateAsyncScope())
            {
                var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
                string[] roles = { "Admin", "Manager", "User" };

                foreach (var role in roles)
                {
                    if (!await roleManager.RoleExistsAsync(role))
                    {
                        var newRole = new IdentityRole
                        {
                            Name = role
                        };

                        var result = await roleManager.CreateAsync(newRole);

                        if (!result.Succeeded)
                        {
                            throw new InvalidOperationException($"Failed to create role {role}");
                        }
                    }
                }
            }
        }
    }
}

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using OAuthAndIdentity.Data;
using OAuthAndIdentity.Dtos.Response;
using OAuthAndIdentity.Exceptions;
using OAuthAndIdentity.Models;

namespace OAuthAndIdentity.Services
{
    public interface IUserService
    {
        Task AddRolesToUser(string userId, IReadOnlyList<string> roles, CancellationToken token);
        Task<List<UserDetailsResponse>> GetUsersWithRole(string role, CancellationToken token);
    }

    internal class UserService(ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager) : IUserService
    {
        public async Task AddRolesToUser(string userId, IReadOnlyList<string> roles, CancellationToken token)
        {
            using var transaction = await context.Database.BeginTransactionAsync(token);

            var user = await userManager.FindByIdAsync(userId);

            if (user is null)
            {
                throw new NotFoundException($"User not found");
            }

            foreach (var roleName in roles)
            {
                var role = await roleManager.FindByNameAsync(roleName);

                if (role is null)
                {
                    throw new NotFoundException("Role not found");
                }

                var checkAlreadyAdded = await userManager.IsInRoleAsync(user, roleName);

                if (checkAlreadyAdded)
                {
                    continue;
                }

                var result = await userManager.AddToRoleAsync(user, roleName);

                if (!result.Succeeded)
                {
                    var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                    throw new BadHttpRequestException(errors);
                }
            }

            await userManager.UpdateSecurityStampAsync(user);
            await transaction.CommitAsync(token);
        }

        public async Task<List<UserDetailsResponse>> GetUsersWithRole(string role, CancellationToken token)
        {
            var users = await context.UserRoles.AsNoTracking()
                .Join(context.Roles.AsNoTracking().Where(r => r.Name == role), ur => ur.RoleId, r => r.Id, (ur, r) => ur)
                .Join(context.Users.AsNoTracking(), ur => ur.UserId, u => u.Id, (ur, u) => new UserDetailsResponse
                {
                    UserId = u.Id,
                    Email = u.Email!,
                    FirstName = u.FirstName,
                    LastName = u.LastName
                })
                .ToListAsync(token);

            return users;
        }
    }
}

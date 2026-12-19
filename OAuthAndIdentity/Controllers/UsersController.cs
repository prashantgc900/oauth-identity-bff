using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OAuthAndIdentity.Dtos.Request;
using OAuthAndIdentity.Dtos.Response;
using OAuthAndIdentity.Services;

namespace OAuthAndIdentity.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class UsersController(IUserService userService) : ControllerBase
    {
        [Authorize(Policy = "ModifyRolePolicy")]
        [HttpPost("{userId}/roles")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddRoleToUser([FromRoute] string userId, [FromBody] AddRoleRequest request)
        {
            await userService.AddRolesToUser(userId, request.Roles, HttpContext.RequestAborted);

            return Ok(new MessageResponse
            {
                Message = "Roles added to user successfully"
            });
        }

        [Authorize(Policy = "ModifyRolePolicy")]
        [HttpGet("roles/{role}")]
        public async Task<IActionResult> GetUsersWithRole([FromRoute] string role)
        {
            var response = await userService.GetUsersWithRole(role, HttpContext.RequestAborted);
            return Ok(response);
        }
    }
}

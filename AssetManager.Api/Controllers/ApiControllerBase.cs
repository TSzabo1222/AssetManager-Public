using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AssetManager.Api.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/[controller]")]
    public abstract class ApiControllerBase : ControllerBase
    {
        protected const string DeleteRoles = "Admin,Manager";

        protected string CurrentUserName =>
            User.Identity?.Name ?? User.FindFirst(ClaimTypes.Name)?.Value ?? "Unknown user";
    }
}

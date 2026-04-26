using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace CS.WebAPI.Security.Controllers
{
    /* ✅ Secure Endpoints for Users */

    [Authorize(Policy = "UserAccess")]
    [ApiController]
    [Route("api/user")]
    public class UserController : ControllerBase
    {
        [HttpGet("profile")]
        public IActionResult GetProfile()
        {
            var email = User.FindFirst(ClaimTypes.Email)?.Value;
            return Ok(new { Message = "User Authenticated", Email = email });
        }
    }

    [Authorize(Policy = "SystemAccess")]
    [ApiController]
    [Route("api/system")]
    public class SystemController : ControllerBase
    {
        [HttpGet("data")]
        public IActionResult GetSystemData()
        {
            var clientId = User.FindFirst("azp")?.Value;
            return Ok(new { Message = "Authorized System Access", ClientId = clientId });
        }
    }
}

using CS.WebAPI.Security.Helper;
using CS.WebAPI.Security.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Graph;

using Microsoft.Identity.Client;
using System;
using System.Linq;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace CS.WebAPI.Security.Controllers
{
    [ApiController]
    [Route("api/systems")]
    public class SystemRegistrationController : ControllerBase
    {
        //private readonly ApplicationDbContext _dbContext;
        private readonly IConfiguration _config;
        private readonly AppRegistrationService _appRegistrationService;

        public SystemRegistrationController(
            /*ApplicationDbContext dbContext, */
            IConfiguration config, AppRegistrationService appRegistrationService)
        {
            //_dbContext = dbContext;
            _config = config;
            _appRegistrationService = appRegistrationService;
        }

        [HttpPost("register")]
        public async Task<IActionResult> RegisterSystem([FromBody] string appDisplayName)
        {
            if (string.IsNullOrWhiteSpace(appDisplayName))
            {
                return BadRequest("Display name cannot be empty.");
            }

            try
            {
                var createdApp = await _appRegistrationService.CreateAppRegistrationAsync(appDisplayName);
                if (createdApp == null)
                {
                    return StatusCode(500, "Failed to create app registration.");
                }
                // Step 3: Encrypt & Save in DB
                /*var encryptedSecret = SecurityHelper.Encrypt(appSecret);
                var system = new SystemEntity
                {
                    Name = request.SystemName,
                    ClientId = appId,
                    ClientSecret = encryptedSecret,
                    TenantId = _dbContext.Tenants.FirstOrDefault(t => t.Name == "Treadstone Enterprises"
               
                CreatedAt = DateTime.UtcNow,
                IsActive = true
                };
                _dbContext.Systems.Add(system);
                await _dbContext.SaveChangesAsync();*/
                return Ok(new { ClientId = appId, ClientSecret = appSecret });
            }
            catch (Exception ex)
            {
                return BadRequest(new { Error = ex.Message });
            }
        }        
    }
}

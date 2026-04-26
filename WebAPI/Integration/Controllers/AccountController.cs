using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.DotNet.MSIdentity.Shared;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Data;
using System.Diagnostics;
using System.IdentityModel.Tokens.Jwt;
using System.Configuration;
using System.Dynamic;
using System.Net.Http.Headers;
using System.Text;
using System.Security.Cryptography;
using CS.Infrastructure.Database;
using CS.Domain.DBEntities.Integration;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using SCS.CC.Models;
using CS.Domain.DTO.Integration;
using CS.Infrastructure.AzureStorage;
using System.IO;
using CS.Common.Options;
using CS.Domain.DBEntities.SaaS;
using CS.Domain.DBEntities.OLD;

namespace CS.WebAPI.Integration
{
    [ApiVersion("1.0")]
    [ApiController]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class AccountController : ControllerBase
    {
        readonly ILogger _Ilogger;
        private readonly IConfiguration _configuration;
        private readonly HttpContext _hContext;

        readonly CIGDbContext _cigDbContext;
        readonly CIGDbService _cigDbService;

        readonly AzureSettings _azureSettings;
        public AccountController(CIGDbContext cigDbContext, ILogger<EventController> ILogger, IConfiguration configuration, IHttpContextAccessor hContext)
        {
            _cigDbContext = cigDbContext;
            _Ilogger = ILogger;
            _configuration = configuration;
            _hContext = hContext.HttpContext;

            _cigDbService = new CIGDbService(cigDbContext);

            _azureSettings = _configuration.GetSection("Azure").Get<AzureSettings>();
        }

        #region 1: Create User Account
        [HttpPost]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [Route("api/v{version:apiVersion}/[controller]")]
        public async Task<IActionResult> PostAsync()
        {
            try
            {
                string requestBody = await new StreamReader(Request.Body).ReadToEndAsync();
                if (requestBody == "")
                {
                    return BadRequest(new { Error = "No data received for creating account" });
                }

                dynamic data = JsonConvert.DeserializeObject<dynamic>(requestBody);

                string? userName = data?.userName;
                if (string.IsNullOrEmpty(userName))
                {
                    return BadRequest(new { Error = "UserName mandatory for creating account" });
                }

                ApplicationUser user = 
                    _cigDbContext.ApplicationUser.Where(u => u.UserName == userName).FirstOrDefault();

                if (user is null)
                {
                    var randomPublicId = new RandomPublicId();
                    string orgPublicId = randomPublicId.generate("Org");

                    Organization org = new Organization
                    {
                        PublicId = orgPublicId
                    };

                    ApplicationUser au = new ApplicationUser
                    {
                        FirstName = data?.firstName,
                        LastName = data?.lastName,
                        UserName = userName
                    };

                    au.Organization = org;

                    _cigDbContext.ApplicationUser.Add(au);

                    await _cigDbContext.SaveChangesAsync();

                    return Ok();
                }
                else
                {
                    return BadRequest(new { Error = "Account already exists" });
                }

            }
            catch (JsonReaderException ex)
            {
                _Ilogger.LogError(ex.ToString());
                return BadRequest(new { Error = "Account request request having invalid Json format" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { Error = ex.Message });
            }
        }
        #endregion

        #region 1: Create Account
        [HttpPost]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [Route("api/v{version:apiVersion}/[controller]/Create")]
        public async Task<IActionResult> CreateAsync()
        {
            try
            {
                string requestBody = await new StreamReader(Request.Body).ReadToEndAsync();
                if (requestBody == "")
                {
                    return BadRequest(new { Error = "No data received for creating account" });
                }

                dynamic data = JsonConvert.DeserializeObject<dynamic>(requestBody);

                string? accountType = data?.accountType;
                string? userName = data?.userName;
                if (string.IsNullOrEmpty(userName))
                {
                    return BadRequest(new { Error = "UserName mandatory for creating account" });
                }

                ApplicationUser user =
                    _cigDbContext.ApplicationUser.Where(u => u.UserName == userName).FirstOrDefault();

                if (user is null)
                {
                    var randomPublicId = new RandomPublicId();
                    string orgPublicId = randomPublicId.generate("Org");

                    Organization org = new Organization
                    {
                        PublicId = orgPublicId
                    };

                    ApplicationUser au = new ApplicationUser
                    {
                        FirstName = data?.firstName,
                        LastName = data?.lastName,
                        UserName = userName
                    };

                    au.Organization = org;

                    _cigDbContext.ApplicationUser.Add(au);

                    await _cigDbContext.SaveChangesAsync();

                    return Ok();
                }
                else
                {
                    return BadRequest(new { Error = "Account already exists" });
                }

            }
            catch (JsonReaderException ex)
            {
                _Ilogger.LogError(ex.ToString());
                return BadRequest(new { Error = "Account request request having invalid Json format" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { Error = ex.Message });
            }
        }
        #endregion

        #region 2: Create transcription event
        [HttpPost]
        [Route("api/v{version:apiVersion}/[controller]/newEvent")]
        public async Task<ActionResult> newEvent()
        {
            var triggerResponse = new HttpResponseMessage();
            _Ilogger.LogInformation("Received new event @ IST : " + TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("India Standard Time")));

            try
            {
                /* Incoming payload
                 * {
                 *      eventCode,
                 *      fileName,
                 *      requestorEmailId
                 * }
                 */
                string requestBody = await new StreamReader(Request.Body).ReadToEndAsync();
                if (requestBody == "")
                {
                    return BadRequest(new { Error = "Missing event request" });
                }

                _Ilogger.LogInformation($"Payload : \n {requestBody}");

                dynamic data = JsonConvert.DeserializeObject<dynamic>(requestBody);

                ClaimsPrincipal cp = _hContext.User;

                var Claims = cp.Claims;

                IEnumerable<Claim> claims = Claims;
                foreach (Claim claim in claims)
                {
                    _Ilogger.LogInformation($"Claim => Type : {claim.Type} & Value : {claim.Value}");
                }

                string? pubCode = Claims.FirstOrDefault(x => x.Type == "PublisherCode")?.Value;
                _Ilogger.LogInformation($"pubCode : {pubCode}");

                Publisher? p = null;

                if (string.IsNullOrEmpty(pubCode))
                {
                    return BadRequest(new { Error = "Invalid claim. Claim for Publisher not found" });
                }
                else
                {
                    p = _cigDbService.GetPublisher(publisherCode: pubCode);
                }

                if (p != null)
                {
                    _Ilogger.LogInformation($"publisher id : {p.ID}");
                }
                else
                {
                    string eMessage = $"Publisher with code {pubCode} not registerd in the system";
                    _Ilogger.LogError($"{eMessage}");
                    return NotFound(new { Error = $"{eMessage}" });
                }
                EventType? et = null;
                string eCode = data?.eventCode;
                et = _cigDbService.GetEventType(eventCode: eCode);
                if (et == null)
                {
                    string eMessage = $"Event with code {eCode} not registered in the system";
                    _Ilogger.LogError($"{eMessage}");
                    return NotFound(new { Error = $"{eMessage}" });
                }

                Processor? eProcessor = null;
                eProcessor = _cigDbContext.Processor.Where(r => r.EventTypeID == et.ID).FirstOrDefault();
                if (eProcessor == null)
                {
                    string eMessage = $"Processor to process event {eCode} not registered in the system";
                    _Ilogger.LogError($"{eMessage}");
                    return NotFound(new { Error = $"{eMessage}" });
                }

                if (pubCode.Contains("genpact.claimsmanager.opsportal"))
                {
                    // TBD: For now, this method only for Portal
                }

                Event e = await _cigDbService.LogTranscriptionEvent(
                    pubPrefix: p.EventPrefix,
                    evPrefix: et.EventPrefix,
                    eventTypeId: et.ID,
                    publisherId: p.ID,
                    data: data);

                _Ilogger.LogInformation($"Created transcription request with ID : {e.ID}");

                return Ok(e.PublicId);
            }
            catch (JsonReaderException ex)
            {
                _Ilogger.LogError(ex.ToString());
                return BadRequest(new { Error = "Transcription request having invalid Json format" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { Error = ex.Message });
            }
        }
        #endregion
    }
}

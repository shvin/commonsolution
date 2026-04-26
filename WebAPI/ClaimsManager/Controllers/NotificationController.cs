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
using CS.Infrastructure.AzureServiceBus;
using CS.Domain.DBEntities.Integration;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using SCS.CC.Models;
using CS.Domain.DTO.Integration;
using System.Text.Json.Serialization;
using CS.Domain.DBEntities.ClaimsManager;
using CS.Domain.Enums;
using GCS.Common.Models.ISS;
using Microsoft.OpenApi.Extensions;
using CS.Domain.Integration;
using CS.Domain.Integration.AdobeSign;
using BC.NetCore.IntegrationServices.Models;
using CS.Domain.Integration.Event;

namespace CS.WebAPI.ClaimsManager
{
    [ApiVersion("1.0")]
    [ApiController]
    //[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class NotificationController : ControllerBase
    {
        readonly ILogger _Ilogger;
        private readonly IConfiguration _configuration;

        readonly CMDbContext _cmDbContext;
        readonly IntSvcsContext _intSvcsContext;
        public NotificationController(CMDbContext cmDbContext, IntSvcsContext intSvcsContext, ILogger<TranscriptionController> ILogger, IConfiguration configuration)
        {
            _cmDbContext = cmDbContext;
            _intSvcsContext = intSvcsContext;
            _Ilogger = ILogger;
            _configuration = configuration;
        }

        [HttpPost]
        [Route("api/v{version:apiVersion}/[controller]")]
        public async Task<ActionResult> Save()
        {
            //return BadRequest(new { Error = "Unit testing!" });
            var triggerResponse = new HttpResponseMessage();
            _Ilogger.LogInformation("Receieved new notification on " + TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("India Standard Time")));

            try
            {
                var body = Request.Body;
                var strBody = new StreamReader(body).ReadToEndAsync().Result;
                if (string.IsNullOrEmpty(strBody))
                    // Ref: https://learn.microsoft.com/en-us/aspnet/core/web-api/action-return-types?view=aspnetcore-6.0
                    return BadRequest(new { Error = "Payload missing" });
                
                _Ilogger.LogInformation($"Notification payload : \n {strBody}");

                var settings = new JsonSerializerSettings
                {
                    NullValueHandling = NullValueHandling.Ignore,
                    MissingMemberHandling = MissingMemberHandling.Ignore
                };

                CSEventResponse? csEventResponse = 
                    JsonConvert.DeserializeObject<CSEventResponse>(strBody, settings);

                return Ok();
            }
            catch (JsonReaderException ex)
            {
                _Ilogger.LogError(ex.ToString());
                return BadRequest(new { Error = "Notification request having invalid Json format" });
            }
            catch (Exception ex)
            {
                _Ilogger.LogError(ex.ToString());
                return BadRequest(new { Error = $"{ex.InnerException.ToString()}" });
            }
        }
    }
}

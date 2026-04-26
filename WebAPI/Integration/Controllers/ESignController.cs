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

namespace CS.WebAPI.Integration
{
    [ApiVersion("1.0")]
    [ApiController]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class ESignController : ControllerBase
    {
        readonly ILogger _Ilogger;
        private readonly IConfiguration _configuration;
        private readonly HttpContext _hContext;

        readonly CIGDbContext _cigDbContext;
        readonly CIGDbService _cigDbService;

        readonly AzureSettings _azureSettings;
        public ESignController(CIGDbContext cigDbContext, ILogger<EventController> ILogger, IConfiguration configuration, IHttpContextAccessor hContext)
        {
            _cigDbContext = cigDbContext;
            _Ilogger = ILogger;
            _configuration = configuration;
            _hContext = hContext.HttpContext;

            _cigDbService = new CIGDbService(cigDbContext);

            _azureSettings = _configuration.GetSection("Azure").Get<AzureSettings>();
        }

        [HttpPost]
        [Route("api/v{version:apiVersion}/[controller]/")]
        public async Task<ActionResult> PostAsync()
        {
            string res;
            var triggerResponse = new HttpResponseMessage();
            _Ilogger.LogInformation("Received new event @ IST : " + TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("India Standard Time")));

            try
            {
                /* Incoming payload
                 * {
                 *      documentName,
                 *      documentType,
                 *      eventCode,
                 *      signerEmailId
                 * }
                 */
                string requestBody = await new StreamReader(Request.Body).ReadToEndAsync();
                if (requestBody == "")
                {
                    // Ref: https://learn.microsoft.com/en-us/aspnet/core/web-api/action-return-types?view=aspnetcore-6.0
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

                string ? pubCode = Claims.FirstOrDefault(x => x.Type == "PublisherCode")?.Value;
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

                #region If Publisher is ClaimsManager AND event related to files, then do file operations
                
                var memoryStream = new MemoryStream();
                Stream fileStream;

                switch (pubCode)
                {
                    case "dev.genpact.claimsmanager.opsportal":
                    case "tst.genpact.claimsmanager.opsportal":
                    case "genpact.claimsmanager.opsportal":
                    case "uat.genpact.claimsmanager.opsportal":
                    case "prd.genpact.claimsmanager.opsportal":

                        AzureFileShareClient azFileShareClient4CMStorage = new AzureFileShareClient(
                            connectionString: _configuration["CS_CM_Storage_ConnectionString"],
                            shareName: _azureSettings.Storage.FileStorage.ClaimsManager.ShareName);

                        _Ilogger.LogInformation($"Fetching file {data?.documentName} from {_azureSettings.Storage.FileStorage.ClaimsManager.ShareName}/{_azureSettings.Storage.FileStorage.ClaimsManager.AdobeSignFolderName}");

                        string dName = data?.documentName;

                        fileStream =
                            await azFileShareClient4CMStorage.GetFileStream(
                                directoryName: _azureSettings.Storage.FileStorage.ClaimsManager.AdobeSignFolderName,
                                fileName: dName);

                        fileStream.CopyTo(memoryStream);

                        AzureFileShareClient azFileShareClient4IntegStorage =
                                new AzureFileShareClient(
                                    accountName: _configuration["StorageAccountName"] ?? "",
                                    accountKey: _configuration["StorageAccountKey"] ?? "",
                                    shareName: _azureSettings.Storage.FileStorage.AdobeSignFolder.Name ?? "");

                        _Ilogger.LogInformation($"copying file {data?.documentName}");

                        await azFileShareClient4IntegStorage.UploadFileAsync(
                            directoryName: _azureSettings.Storage.FileStorage.AdobeSignFolder.BTSWorkAuthZDirectory,
                            fileName: dName,
                            fileStream: memoryStream);

                        _Ilogger.LogInformation("copied!");

                        break;

                    case "default":
                        // If publisher is not ClaimsManager, for now, do not do anything
                        break;
                }

                #endregion

                Event e = await _cigDbService.LogEsignEvent(
                    pubPrefix: p.EventPrefix,
                    evPrefix: et.EventPrefix,
                    eventTypeId: et.ID,
                    publisherId: p.ID,
                    data: data);

                _Ilogger.LogInformation($"Created event with ID : {e.ID}");

                return Ok(e.PublicId);
            }
            catch (JsonReaderException ex)
            {
                _Ilogger.LogError(ex.ToString());
                return BadRequest(new { Error = "Event request having invalid Json format" });
            }
        }
    }
}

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
    public class EventController : ControllerBase
    {
        readonly ILogger _Ilogger;
        private readonly IConfiguration _configuration;
        private readonly HttpContext _hContext;

        readonly CIGDbContext _cigDbContext;
        readonly CIGDbService _cigDbService;

        readonly AzureSettings _azureSettings;
        public EventController(CIGDbContext cigDbContext, ILogger<EventController> ILogger, IConfiguration configuration, IHttpContextAccessor hContext)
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
        public async Task<ActionResult> CreateEvent()
        {
            string res;
            var triggerResponse = new HttpResponseMessage();
            _Ilogger.LogInformation("Received new event @ IST : " + TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("India Standard Time")));

            try
            {
                var body = Request.Body;
                var strBody = new StreamReader(body).ReadToEndAsync().Result;
                if (strBody == "")
                {
                    // Ref: https://learn.microsoft.com/en-us/aspnet/core/web-api/action-return-types?view=aspnetcore-6.0
                    return BadRequest(new { Error = "Missing event request" });
                }
                
                _Ilogger.LogInformation($"Payload : \n {strBody}");

                var content = JsonConvert.DeserializeObject<dynamic>(strBody);
                string contentString = JsonConvert.SerializeObject(content);
                EventDTO? ie = JsonConvert.DeserializeObject<EventDTO>(contentString);
                string eventPayload = JsonConvert.SerializeObject(ie.EventPayload);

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
                et = _cigDbService.GetEventType(eventCode: ie.EventCode);
                if (et == null)
                {
                    string eMessage = $"Event with code {ie.EventCode} not registered in the system";
                    _Ilogger.LogError($"{eMessage}");
                    return NotFound(new { Error = $"{eMessage}" });
                }

                Processor? eProcessor = null;
                eProcessor = _cigDbContext.Processor.Where(r => r.EventTypeID == et.ID).FirstOrDefault();
                if (eProcessor == null)
                {
                    string eMessage = $"Processor to process event {ie.EventCode} not registered in the system";
                    _Ilogger.LogError($"{eMessage}");
                    return NotFound(new { Error = $"{eMessage}" });
                }

                #region If Publisher is ClaimsManager, then initialize DB and Storage connections

                string cmDbConnString = string.Empty;
                string cmAudioFileShareName = string.Empty;

                if (pubCode.Contains("genpact.claimsmanager.opsportal"))
                {
                    cmDbConnString = _configuration["CS_CM_Storage_ConnectionString"];
                    cmAudioFileShareName = _configuration["CS_CM_Storage_AudioShareName"];
                }

                /*switch (pubCode)
                {
                    case "dev.genpact.claimsmanager.opsportal":

                        cmDbConnString = _configuration["CS_CM_DEV_Storage_ConnectionString"];
                        cmAudioFileShareName = _configuration["CS_CM_DEV_Storage_AudioShareName"];

                        break;

                    case "tst.genpact.claimsmanager.opsportal":
                    case "genpact.claimsmanager.opsportal":

                        cmDbConnString = _configuration["CS_CM_TST_Storage_ConnectionString"];
                        cmAudioFileShareName = _configuration["CS_CM_TST_Storage_AudioShareName"];

                        break;

                    case "uat.genpact.claimsmanager.opsportal":

                        cmDbConnString = _configuration["CS_CM_UAT_Storage_ConnectionString"];
                        cmAudioFileShareName = _configuration["CS_CM_UAT_Storage_AudioShareName"];

                        break;

                    case "prd.genpact.claimsmanager.opsportal":

                        cmDbConnString = _configuration["CS_CM_PRD_Storage_ConnectionString"];
                        cmAudioFileShareName = _configuration["CS_CM_PRD_Storage_AudioShareName"];

                        break;

                    case "default":

                        break;
                }*/

                #endregion

                #region If Publisher is ClaimsManager AND event related to files, then do file operations

                AzureFileShareClient azFileShareClient4CMStorage;
                AzureFileShareClient azFileShareClient4IntegStorage;

                var memoryStream = new MemoryStream();
                Stream fileStream;

                switch (pubCode)
                {
                    case "dev.genpact.claimsmanager.opsportal":
                    case "tst.genpact.claimsmanager.opsportal":
                    case "genpact.claimsmanager.opsportal":
                    case "uat.genpact.claimsmanager.opsportal":
                    case "prd.genpact.claimsmanager.opsportal":

                        var jo = JObject.Parse(eventPayload);

                        if (
                            string.Equals(ie.EventCode, "content.inventory.recording") || 
                            string.Equals(ie.EventCode, "document.esign.adobe")
                        )
                        {
                            string fileNameOnDrive = jo["GeneratedName"].Value<string>();

                            string fileNameOnDisplay = jo["OriginalName"].Value<string>();
                            if (!Path.HasExtension(fileNameOnDisplay))
                            {
                                if (string.Equals(ie.EventCode, "content.inventory.recording"))
                                {
                                    _Ilogger.LogInformation("file name has no extension. adding default : .mp3");
                                    fileNameOnDisplay = fileNameOnDisplay + ".mp3";
                                }
                                if (string.Equals(ie.EventCode, "document.esign.adobe"))
                                {
                                    _Ilogger.LogInformation("file name has no extension. adding default : .pdf");
                                    fileNameOnDisplay = fileNameOnDisplay + ".pdf";
                                }
                            }

                            azFileShareClient4CMStorage = new AzureFileShareClient(
                                connectionString: cmDbConnString,
                                shareName: cmAudioFileShareName);

                            _Ilogger.LogInformation($"fetching file {fileNameOnDrive} from {cmAudioFileShareName}");

                            fileStream =
                                await azFileShareClient4CMStorage.GetFileStream(
                                    directoryName: "TranscriptionFiles",
                                    fileName: fileNameOnDrive);

                            fileStream.CopyTo(memoryStream);

                            azFileShareClient4IntegStorage =
                                    new AzureFileShareClient(
                                        accountName: _configuration["StorageAccountName"] ?? "",
                                        accountKey: _configuration["StorageAccountKey"] ?? "",
                                        shareName: _configuration["CS_CIG_ShareName"] ?? "");

                            _Ilogger.LogInformation($"copying file {fileNameOnDisplay}");

                            await azFileShareClient4IntegStorage.UploadFileAsync(
                                directoryName: _configuration["CS_CIG_Transcription"],
                                fileName: fileNameOnDisplay,
                                fileStream: memoryStream);

                            _Ilogger.LogInformation("copied!");
                        }

                        break;

                    case "default":
                        // If publisher is not ClaimsManager, for now, do not do anything
                        break;
                }

                #endregion

                Event e = await _cigDbService.LogEvent(
                    pubPrefix: p.EventPrefix,
                    evPrefix: et.EventPrefix,
                    eventTypeId: et.ID,
                    publisherId: p.ID,
                    eventDto: ie);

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

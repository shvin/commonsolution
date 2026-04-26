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
using Azure.Storage.Sas;
using Azure.Storage;

namespace CS.WebAPI.Integration
{
    [ApiVersion("1.0")]
    [ApiController]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class TranscriptionController : ControllerBase
    {
        readonly ILogger _Ilogger;
        private readonly IConfiguration _configuration;
        private readonly HttpContext _hContext;

        readonly CIGDbContext _cigDbContext;
        readonly CIGDbService _cigDbService;

        readonly AzureSettings _azureSettings;
        public TranscriptionController(CIGDbContext cigDbContext, ILogger<EventController> ILogger, IConfiguration configuration, IHttpContextAccessor hContext)
        {
            _cigDbContext = cigDbContext;
            _Ilogger = ILogger;
            _configuration = configuration;
            _hContext = hContext.HttpContext;

            _cigDbService = new CIGDbService(cigDbContext);

            _azureSettings = _configuration.GetSection("Azure").Get<AzureSettings>();
        }

        #region 1: Fetch all transcription events
        [HttpGet]
        [Route("api/v{version:apiVersion}/[controller]/ContentInventory")]
        public IActionResult ContentInventory(string userName)
        {
            var invHeaders = _cigDbService.GetInventoryHeaders(userName);

            if (invHeaders is null)
                return new OkResult();

            return new OkObjectResult(JsonConvert.SerializeObject(invHeaders));
        }
        #endregion

        #region 2: Create transcription event
        [HttpPost]
        [Route("api/v{version:apiVersion}/[controller]/")]
        public async Task<ActionResult> PostAsync()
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
                    return BadRequest(new { 
                        status = "error",
                        description = "Missing event request",
                        public_id = "" });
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
                    return BadRequest(new {
                        status = "error",
                        description = "Invalid claim. Claim for Publisher not found",
                        public_id = ""});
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
                    return NotFound(new {
                        status = "error",
                        description = $"{eMessage}",
                        public_id = ""});
                }
                EventType? et = null;
                string eCode = data?.eventCode;
                et = _cigDbService.GetEventType(eventCode: eCode);
                if (et == null)
                {
                    string eMessage = $"Event with code {eCode} not registered in the system";
                    _Ilogger.LogError($"{eMessage}");
                    return NotFound(new {
                        status = "error",
                        description = $"{eMessage}",
                        public_id = ""
                    });
                }

                Processor? eProcessor = null;
                eProcessor = _cigDbContext.Processor.Where(r => r.EventTypeID == et.ID).FirstOrDefault();
                if (eProcessor == null)
                {
                    string eMessage = $"Processor to process event {eCode} not registered in the system";
                    _Ilogger.LogError($"{eMessage}");
                    return NotFound(new {
                        status = "error",
                        description = $"{eMessage}",
                        public_id = ""});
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

                return Ok(new {
                    status = "success",
                    description = "",
                    public_id = e.PublicId
                });
            }
            catch (JsonReaderException ex)
            {
                _Ilogger.LogError(ex.ToString());
                return BadRequest(new {
                    status = "error",
                    description = "Transcription request having invalid Json format",
                    public_id = ""});
            }
            catch (Exception ex)
            {
                return BadRequest(new {
                    status = "error",
                    description = $"{ex.Message}",
                    public_id = ""});
            }
        }
        #endregion

        #region 3: Fetch details of a transcription
        [HttpGet]
        [Route("api/v{version:apiVersion}/[controller]/{ID}")]
        public IActionResult Details(string ID)
        {
            dynamic outObject = new ExpandoObject();

            Event e = _cigDbContext.Event.Where(e => e.PublicId == ID).FirstOrDefault();
            if (e is null)
            {
                return NotFound(new { Error = "Transcription request not found" });
            }

            dynamic payload = JsonConvert.DeserializeObject(e.Payload);
            string generatedName = payload.fileName;

            outObject.nameOfTranscribedFile = generatedName;

            ViewAIProcessingResult aiResults = _cigDbService.GetAIProcessingResults(ID).FirstOrDefault();
            if (aiResults is not null)
            {
                var jo = JObject.Parse(aiResults.AiResultJson);

                var items = jo.ContainsKey("Items") ? jo["Items"] : null;

                outObject.items = aiResults.AiResultJson;
                outObject.audiotext = aiResults.AiResultText;
                outObject.formattedtext = aiResults.AiFormattedResultHtml;
            }

            return new OkObjectResult(JsonConvert.SerializeObject(outObject));
        }
        #endregion

        #region 4: Save transcription
        [HttpPut]
        [Route("api/v{version:apiVersion}/[controller]/{ID}")]
        public async Task<ActionResult> PutAsync(string ID)
        {
            try
            {
                var status = false;
                string ePubId = ID;

                var body = Request.Body;
                var strBody = new StreamReader(body).ReadToEndAsync().Result;
                if (strBody == "")
                {
                    return BadRequest(new { Error = "Missing body" });
                }

                _Ilogger.LogInformation($"Payload : \n {strBody}");

                List<dynamic> iList = JsonConvert.DeserializeObject<List<dynamic>>(strBody);

                Event e = _cigDbContext.Event.Where(e => e.PublicId == ID).FirstOrDefault();

                dynamic root = new ExpandoObject();
                root.Items = iList;

                string updatedJson = JsonConvert.SerializeObject(root);

                AIProcessingResult apr =
                    _cigDbContext.AIProcessingResult.Single(apr => apr.EventId == e.ID);

                apr.JsonResult = updatedJson;

                _cigDbContext.AIProcessingResult.Update(apr);
                _cigDbContext.SaveChanges();

                status = true;

                return Ok();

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

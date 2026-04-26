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
    public class PricingController : ControllerBase
    {
        readonly ILogger _Ilogger;
        private readonly IConfiguration _configuration;
        private readonly HttpContext _hContext;

        readonly CIGDbContext _cigDbContext;
        readonly CIGDbService _cigDbService;

        readonly AzureSettings _azureSettings;
        public PricingController(CIGDbContext cigDbContext, ILogger<PricingController> ILogger, IConfiguration configuration, IHttpContextAccessor hContext)
        {
            _cigDbContext = cigDbContext;
            _Ilogger = ILogger;
            _configuration = configuration;
            _hContext = hContext.HttpContext;

            _cigDbService = new CIGDbService(cigDbContext);

            _azureSettings = _configuration.GetSection("Azure").Get<AzureSettings>();
        }

        #region 1: Fetch all pricing events
        [HttpGet]
        [Route("api/v{version:apiVersion}/[controller]")]
        public IActionResult GetAsync(string userName)
        {
            List<Events> events = _cigDbService.GetEvents("content.inventory.pricing", userName);

            if (events is null)
                return new OkResult();

            return new OkObjectResult(JsonConvert.SerializeObject(events));
        }
        #endregion

        #region 2: Create pricing event
        [HttpPost]
        [Route("api/v{version:apiVersion}/[controller]/{ID}")]
        public async Task<ActionResult> PostAsync(string ID)
        {
            var triggerResponse = new HttpResponseMessage();
            _Ilogger.LogInformation("Received new pricing request @ IST : " + TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("India Standard Time")));

            try
            {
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
                    _Ilogger.LogInformation($"Claim => Type : {claim.Type} & Value : {claim.Value}");

                string? pubCode = Claims.FirstOrDefault(x => x.Type == "PublisherCode")?.Value;
                if (string.IsNullOrEmpty(pubCode))
                    return BadRequest(new { Error = "Invalid claim. Claim for Publisher not found" });

                Publisher? p = _cigDbService.GetPublisher(publisherCode: pubCode);
                if (p is null)
                    return NotFound(new { Error = $"Could not find publisher with code {pubCode}" });
                
                EventType? et = _cigDbService.GetEventType(eventCode: "content.inventory.pricing");
                if (et == null)
                    return NotFound(new { Error = $"Could not find event type with code: content.inventory.pricing" });
                
                Event e = _cigDbContext.Event.Where(e => e.PublicId == ID).FirstOrDefault();
                if (e is null)
                    return NotFound(new { Error = $"Could not find Transcription request: {ID}" });

                ViewAIProcessingResult aiResults = _cigDbService.GetAIProcessingResults(ID).FirstOrDefault();
                if (aiResults is null)
                    return NotFound(new { Error = $"Could not find AI Results for transcription request: {e.PublicId}" });

                var jo = JObject.Parse(aiResults.AiResultJson);

                var items = jo.ContainsKey("Items") ? jo["Items"] : null;
                if (items is null)
                    return NotFound(new { Error = $"Could not find Items in AI Results for transcription request: {e.PublicId}" });

                EventAdditionalProperties eap =
                    _cigDbContext.EventAdditionalProperties
                    .Where(x => x.EventID == e.ID && x.PropertyName == "FileName")
                    .FirstOrDefault();

                EventAdditionalPropertiesDTO eapDto = new EventAdditionalPropertiesDTO();
                eapDto.PropertyName = eap.PropertyName;
                eapDto.PropertyValue = eap.PropertyValue;

                EventDTO eventDtoModel = new EventDTO();
                eventDtoModel.EventCode = "content.inventory.pricing";
                eventDtoModel.EventPayload = items;
                eventDtoModel.IntegrationRefNumber = e.ID.ToString();
                eventDtoModel.CustomProperties = new List<EventAdditionalPropertiesDTO>();
                eventDtoModel.CustomProperties.Add(eapDto);

                Event e1 = await _cigDbService.LogAmazonSearchEvent(
                    pubPrefix: p.EventPrefix,
                    evPrefix: et.EventPrefix,
                    eventTypeId: et.ID,
                    publisherId: p.ID,
                    data: data,
                    eventDto: eventDtoModel);
                    
                _Ilogger.LogInformation($"Created pricing request with ID : {e1.PublicId}");

                return Ok($"Created pricing request with ID : {e1.PublicId}");                
            }
            catch (JsonReaderException ex)
            {
                _Ilogger.LogError(ex.ToString());
                return BadRequest(new { Error = $"Pricing request having invalid Json format: {ex.ToString()}" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { Error = ex.Message });
            }
        }
        #endregion        

        #region 3: Fetch pricing summary
        [HttpGet]
        [Route("api/v{version:apiVersion}/[controller]/{ID}/Summary")]
        public IActionResult GetSummaryAsync(string ID)
        {
            Event pricingEvent = _cigDbContext.Event.Where(x => x.PublicId == ID).FirstOrDefault();

            var results = new object();

            if (pricingEvent != null)
            {
                using (_cigDbContext)
                {
                    results =
                        (
                            from aci in _cigDbContext.AssessmentContentItem
                            where aci.EventID == pricingEvent.ID
                            select new
                            {
                                aci.ID,
                                aci.Description,
                                aci.Make,
                                aci.Model,
                                aci.PricingContentItems.Count
                            }
                        ).ToList();
                }
            }

            if (results is null)
                return new OkResult();

            return new OkObjectResult(JsonConvert.SerializeObject(results));
        }
        #endregion

        #region 4: Fetch pricing details
        [HttpGet]
        [Route("api/v{version:apiVersion}/[controller]/{eventPublicID}/Details/{assessmentID}")]
        public IActionResult GetDetailsAsync(int assessmentID)
        {
            var results = 
                _cigDbContext.PricingContentItem
                .Where(x => x.AssessmentContentItemID == assessmentID)
                .ToList();

            if (results is null)
                return new NotFoundResult();

            return new OkObjectResult(JsonConvert.SerializeObject(results));
        }
        #endregion
    }
}

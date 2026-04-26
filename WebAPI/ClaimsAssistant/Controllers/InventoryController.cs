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
using CS.Domain.DBEntities.ClaimsAssistant;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using SCS.CC.Models;
using CS.Domain.DTO.Integration;
using System.Text.Json.Serialization;
using CS.Domain.Enums;
using GCS.Common.Models.ISS;
using Microsoft.OpenApi.Extensions;
using System.ComponentModel.DataAnnotations;
using System.Reflection;
using InventoryLine = CS.Domain.DBEntities.ClaimsAssistant.InventoryLine;
using CS.Domain.DBEntities.Integration;
using CS.Domain.Integration.Event;
using CS.Domain.Integration.SerpAPI;
using CS.Domain.Integration.Amazon;
using System.Globalization;
using Microsoft.SqlServer.Server;
using CS.Common.Options;
using CS.Infrastructure.SerpAPI;

namespace CS.WebAPI.ClaimsManager
{
    [ApiVersion("1.0")]
    [ApiController]
    //[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class InventoryController : ControllerBase
    {
        readonly ILogger _Ilogger;
        private readonly IConfiguration _configuration;

        readonly CIGDbContext _cigDbContext;
        readonly CIGDbService _cigDbService;
        public InventoryController(CIGDbContext cigDbContext, ILogger<InventoryController> ILogger, IConfiguration configuration)
        {
            _cigDbContext = cigDbContext;
            _Ilogger = ILogger;
            _configuration = configuration;

            _cigDbService = new CIGDbService(cigDbContext);
        }

        #region 1: Fetch all inventory headers
        [HttpGet]
        [Route("api/v{version:apiVersion}/[controller]")]
        public IActionResult Index(string userName)
        {
            var invHeaders = _cigDbService.GetInventoryHeaders(userName);

            if (invHeaders is null)
                return new OkResult();

            return new OkObjectResult(JsonConvert.SerializeObject(invHeaders));
        }
        #endregion

        #region 2: Fetch details of a transcription
        [HttpGet]
        [Route("api/v{version:apiVersion}/[controller]/{ID}")]
        public IActionResult Details(string ID)
        {
            dynamic outObject = new ExpandoObject();

            InventoryHeader? ih = _cigDbContext.InventoryHeader.Where(e => e.PublicId == ID).FirstOrDefault();
            if (ih is null)
            {
                return NotFound(new { Error = "Inventory not found" });
            }

            outObject.nameOfTranscribedFile = ih.SourceEntityName;
            
            outObject.audiotext = ih.TextResult;
            outObject.formattedtext = ih.FormattedHtmlResult;

            var iLs = 
                _cigDbContext.InventoryLine.Where(e => e.InventoryHeaderID == ih.ID).ToList();

            if (iLs is not null)
                outObject.items = JsonConvert.SerializeObject(iLs);


            return new OkObjectResult(JsonConvert.SerializeObject(outObject));
        }
        #endregion

        #region 3: Set inventory to QA Reviewed
        [HttpPut]
        [Route("api/v{version:apiVersion}/[controller]/{ID}")]
        public async Task<ActionResult> PutAsync(string ID)
        {
            try
            {
                string ePubId = ID;

                InventoryHeader ih = 
                    _cigDbContext.InventoryHeader.Where(x => x.PublicId == ePubId).FirstOrDefault();

                if (ih is null)
                    return NotFound();

                ih.Status = "Pricing";

                
                _cigDbContext.InventoryHeader.Update(ih);
                _cigDbContext.SaveChanges();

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

        #region 4: Create quote for Inventory line (Add to basket)
        [HttpPost("api/v{version:apiVersion}/[controller]/Item/{itemPublicId}/Quote")]
        public async Task<IActionResult> CreateQuoteForInventoryLine()
        {
            try
            {
                var body = Request.Body;
                var strBody = new StreamReader(body).ReadToEndAsync().Result;
                if (string.IsNullOrEmpty(strBody))
                    return BadRequest(
                        new
                        {
                            invitem_publicId = "",
                            invitem_description = "",
                            linequote_created = false,
                            linequote_publicId = "",
                            error_message = "Did not receive item details for adding to cart"

                        });

                _Ilogger.LogInformation($"Inventory item payload : \n {strBody}");

                var settings = new JsonSerializerSettings
                {
                    NullValueHandling = NullValueHandling.Ignore,
                    MissingMemberHandling = MissingMemberHandling.Ignore
                };

                dynamic invLine = JsonConvert.DeserializeObject<dynamic>(strBody, settings);

                string a = (string)invLine.invItemPublicId;
                string b = (string)invLine.product_title;
                decimal c = (decimal)invLine.price;
                string d = (string)invLine.source;
                string e = (string)invLine.product_link;

                (Boolean IsCreated, string lineQuotePublicId, string errorMessage) = 
                    await _cigDbService.NewInventoryLineQuote(
                        (string)invLine.invItemPublicId,
                        (string)invLine.product_title,
                        (decimal)invLine.price,
                        (string)invLine.source,
                        (string)invLine.product_link);

                return Ok(
                    new 
                    {
                        invitem_publicId = (string)invLine.invItemPublicId,
                        invitem_description = (string)invLine.product_title,
                        linequote_created =  IsCreated, 
                        linequote_publicId = lineQuotePublicId,
                        error_message = errorMessage
                    });
            }
            catch (JsonReaderException ex)
            {
                _Ilogger.LogError(ex.ToString());
                return BadRequest(
                    new 
                    {
                        invitem_publicId = "",
                        invitem_description = "",
                        linequote_created = false,
                        linequote_publicId = "",
                        error_message = "Request having invalid Json format"
                        
                    });
            }
            catch (Exception ex)
            {
                _Ilogger.LogError(ex.ToString());
                return BadRequest(
                    new 
                    {
                        invitem_publicId = "",
                        invitem_description = "",
                        linequote_created = false,
                        linequote_publicId = "",
                        error_message = $"{ex.InnerException.ToString()}"
                    });
            }
        }
        #endregion

        #region 5: Delete quote for Inventory line (Delete from basket)
        [HttpDelete("api/v{version:apiVersion}/[controller]/Item/{itemPublicId}/QuoteDelete")]
        public async Task<IActionResult> DeleteInventoryLineQuote(string itemPublicId)
        {
            try
            {
                (Boolean IsDeleted, string errorMessage) =
                    await _cigDbService.DeleteInventoryLineQuote(itemPublicId);

                return Ok(new
                {
                    deleted = IsDeleted,
                    error_message = errorMessage
                });
            }            
            catch (Exception ex)
            {
                _Ilogger.LogError(ex.ToString());
                return BadRequest(
                    new
                    {
                        deleted = false,
                        error_message = $"{ex.InnerException.ToString()}"
                    });
            }
        }
        #endregion

        #region 6: Get quote for Inventory line (Get from basket)
        [HttpGet("api/v{version:apiVersion}/[controller]/Item/{itemPublicId}/Quote")]
        public IActionResult GetQuoteForInventoryLine(string itemPublicId)
        {
            try
            {
                if (string.IsNullOrEmpty(itemPublicId))
                    return NotFound();

                var invLineQuote = _cigDbService.GetInventoryLineQuote(itemPublicId);

                return Ok(invLineQuote);
            }
            catch (Exception ex)
            {
                _Ilogger.LogError(ex.ToString());
                return BadRequest();
            }
        }
        #endregion

        #region 7: Get count of Inventory line Quote (Get basket count)
        [HttpGet("api/v{version:apiVersion}/[controller]/{InventoryPublicId}/QuotedItems")]
        public IActionResult GetAllQuotedItems(string inventoryPublicId)
        {
            try
            {
                if (string.IsNullOrEmpty(inventoryPublicId))
                    return NotFound();

                var quotesForAnInventory = _cigDbService.GetAllQuotedItems(inventoryPublicId);

                return Ok(quotesForAnInventory);
            }
            catch (Exception ex)
            {
                _Ilogger.LogError(ex.ToString());
                return BadRequest();
            }
        }
        #endregion

        #region 8: LKQ search for Inventory line
        [HttpGet("api/v{version:apiVersion}/[controller]/Item/{itemPublicId}/LKQSearch")]
        public async Task<IActionResult> CreateInventoryLKQSearch(string itemPublicId, string query)
        {
            try
            {
                /*var body = Request.Body;
                var strBody = new StreamReader(body).ReadToEndAsync().Result;
                if (string.IsNullOrEmpty(strBody))
                    return BadRequest(
                        new
                        {
                            lkqsearch_created = false,
                            lkqsearch_publicId = "",
                            error_message = "Did not receive json for logging the search results"

                        });

                //_Ilogger.LogInformation($"LKQ search payload : \n {strBody}");

                var settings = new JsonSerializerSettings
                {
                    NullValueHandling = NullValueHandling.Ignore,
                    MissingMemberHandling = MissingMemberHandling.Ignore
                };

                dynamic lkqSearch = JsonConvert.DeserializeObject<dynamic>(strBody, settings);

                InventoryLKQSearch invLkqSearch = new InventoryLKQSearch();

                invLkqSearch.SearchApi = ((LKQSearchApiType)lkqSearch.SearchApi).GetDisplayName();

                if ((LKQSearchApiType)lkqSearch.SearchApi == LKQSearchApiType.SerpApi)
                {
                    SerpAPIResponse serpAPIResponse = 
                        JsonConvert.DeserializeObject<SerpAPIResponse>(
                            JsonConvert.SerializeObject(lkqSearch.SerpApiResponse));
                    invLkqSearch.SerpApiEngine = serpAPIResponse.search_parameters.engine;
                    invLkqSearch.SerpApiSearchQuery = serpAPIResponse.search_parameters.q;
                    invLkqSearch.SerpApiResultId = serpAPIResponse.search_metadata.id;

                    // Ref: https://chatgpt.com/c/67a344e8-7d98-8008-a306-d0125580e5f1

                    string format = "yyyy-MM-dd HH:mm:ss 'UTC'";

                    DateTimeOffset.TryParseExact(serpAPIResponse.search_metadata.created_at, format, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out DateTimeOffset created_at_offset);
                    invLkqSearch.SerpApiStartedAt = created_at_offset.UtcDateTime;
                    
                    DateTimeOffset.TryParseExact(serpAPIResponse.search_metadata.processed_at, format, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out DateTimeOffset processed_at_offset);
                    invLkqSearch.SerpApiCompletedAt = processed_at_offset.UtcDateTime;

                    invLkqSearch.SerpApiResultsJson = JsonConvert.SerializeObject(serpAPIResponse.shopping_results); ;
                    invLkqSearch.SerpApiResultsHtml = serpAPIResponse.search_metadata.raw_html_file;
                }

                if ((LKQSearchApiType)lkqSearch.SearchApi == LKQSearchApiType.AmazonBusinessApi)
                {
                    invLkqSearch.AmazonApiSearchQuery = lkqSearch.AmazonSearchQuery;

                    invLkqSearch.AmazonApiResultsJson = 
                        JsonConvert.SerializeObject(lkqSearch.AmazonApiResponse);

                    string format = "M/d/yyyy h:mm:ss tt";

                    DateTime.TryParseExact((string)lkqSearch.AmazonSearchStartedAt, format, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime amazonSearchStartedAt);
                    invLkqSearch.AmazonApiStartedAt = amazonSearchStartedAt;

                    DateTime.TryParseExact((string)lkqSearch.AmazonSearchCompletedAt, format, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime amazonSearchCompletedAt);
                    invLkqSearch.AmazonApiCompletedAt = amazonSearchCompletedAt;
                }*/

                SerpAPISettings _serpApiSettings = _configuration.GetSection("SerpApi").Get<SerpAPISettings>();

                SerpAPIClient serpAPIClient = new SerpAPIClient(_serpApiSettings);
                SerpAPIResponse serpAPIResponse = await serpAPIClient.SearchGoogleShopping(query);

                InventoryLKQSearch invLkqSearch = new InventoryLKQSearch();

                invLkqSearch.SearchApi = LKQSearchApiType.SerpApi.GetDisplayName();

                invLkqSearch.SerpApiEngine = serpAPIResponse.search_parameters.engine;
                invLkqSearch.SerpApiSearchQuery = serpAPIResponse.search_parameters.q;
                invLkqSearch.SerpApiResultId = serpAPIResponse.search_metadata.id;

                string format = "yyyy-MM-dd HH:mm:ss 'UTC'";

                DateTimeOffset.TryParseExact(serpAPIResponse.search_metadata.created_at, format, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out DateTimeOffset created_at_offset);
                invLkqSearch.SerpApiStartedAt = created_at_offset.UtcDateTime;

                DateTimeOffset.TryParseExact(serpAPIResponse.search_metadata.processed_at, format, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out DateTimeOffset processed_at_offset);
                invLkqSearch.SerpApiCompletedAt = processed_at_offset.UtcDateTime;

                invLkqSearch.SerpApiResultsJson = JsonConvert.SerializeObject(serpAPIResponse.shopping_results); ;
                invLkqSearch.SerpApiResultsHtml = serpAPIResponse.search_metadata.raw_html_file;

                (Boolean IsCreated, string publicId, string message) =
                    await _cigDbService.CreateInventoryLKQSearch(itemPublicId, invLkqSearch);

                return Ok(
                    new
                    {
                        lkqSearchPublicId = publicId,
                        searchResults = JsonConvert.SerializeObject(serpAPIResponse),
                        error = ""
                    });
            }
            catch (JsonReaderException ex)
            {
                _Ilogger.LogError(ex.ToString());
                return BadRequest(
                    new
                    {
                        lkqSearchPublicId = "",
                        searchResults = "",
                        error = "Request having invalid Json format"

                    });
            }
            catch (Exception ex)
            {
                _Ilogger.LogError(ex.ToString());
                return BadRequest(
                    new
                    {
                        lkqsearch_created = false,
                        lkqsearch_publicId = "",
                        message = $"{ex.StackTrace}"
                    });
            }
        }
        #endregion

        #region 9: Create quotes for Inventory lines (Process AI LKQ Response)
        [HttpPost("api/v{version:apiVersion}/[controller]/{InventoryPublicId}/LkqQuotes")]
        public async Task<IActionResult> LkqQuotes()
        {
            try
            {
                var body = Request.Body;
                var strBody = new StreamReader(body).ReadToEndAsync().Result;
                if (string.IsNullOrEmpty(strBody))
                    return BadRequest(
                        new
                        {
                            IsSuccess = false,
                            ErrorMessage = "Request body missing"
                        });

                _Ilogger.LogInformation($"AI LKQ search response : \n {strBody}");

                var settings = new JsonSerializerSettings
                {
                    NullValueHandling = NullValueHandling.Ignore,
                    MissingMemberHandling = MissingMemberHandling.Ignore
                };

                List<InventoryLineQuoteDTO> invLineQuotes = 
                    JsonConvert.DeserializeObject<List<InventoryLineQuoteDTO>>(strBody, settings);

                (Boolean IsCreated, string errorMessage) =
                    await _cigDbService.CreateBulkInventoryLineQuote(invLineQuotes);

                return Ok(
                    new
                    {
                        IsSuccess = IsCreated,
                        ErrorMessage = errorMessage
                    });
            }
            catch (JsonReaderException ex)
            {
                _Ilogger.LogError(ex.ToString());
                return BadRequest(
                    new
                    {
                        IsSuccess = false,
                        ErrorMessage = "Request having invalid Json format"

                    });
            }
            catch (Exception ex)
            {
                _Ilogger.LogError(ex.ToString());
                return BadRequest(
                    new
                    {
                        IsSuccess = false,
                        ErrorMessage = $"{ex.InnerException.ToString()}"
                    });
            }
        }
        #endregion
    }
    public static class EnumExtensions
    {
        public static string GetDisplayName(this Enum enumValue)
        {
            return enumValue.GetType()
                .GetMember(enumValue.ToString())
                .First()
                .GetCustomAttribute<DisplayAttribute>()
                ?.GetName();
        }
    }
    public class TranscriptionPayload
    {
        public string EventPublicID  { get; set; }
        public string Content { get; set; }
    }
}

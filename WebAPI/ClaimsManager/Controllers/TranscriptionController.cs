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
using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace CS.WebAPI.ClaimsManager
{
    [ApiVersion("1.0")]
    [ApiController]
    //[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class TranscriptionController : ControllerBase
    {
        readonly ILogger _Ilogger;
        private readonly IConfiguration _configuration;

        readonly CMDbContext _cmDbContext;
        readonly CADbContext _caDbContext;
        public TranscriptionController(CADbContext caDbContext, CMDbContext cmDbContext, ILogger<TranscriptionController> ILogger, IConfiguration configuration)
        {
            _cmDbContext = cmDbContext;
            _caDbContext = caDbContext;
            _Ilogger = ILogger;
            _configuration = configuration;
        }

        [HttpPost]
        [Route("api/v{version:apiVersion}/[controller]/{EventPublicID}")]
        public async Task<ActionResult> Save(string EventPublicID)
        {
            var triggerResponse = new HttpResponseMessage();
            _Ilogger.LogInformation("Receieved new Transcription on " + TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("India Standard Time")));

            try
            {
                var body = Request.Body;
                var strBody = new StreamReader(body).ReadToEndAsync().Result;
                if (strBody == "")
                {
                    // Ref: https://learn.microsoft.com/en-us/aspnet/core/web-api/action-return-types?view=aspnetcore-6.0
                    return BadRequest(new { Error = "Missing transcription request" });
                }
                
                _Ilogger.LogInformation($"Transcription payload : \n {strBody}");

                var settings = new JsonSerializerSettings
                {
                    NullValueHandling = NullValueHandling.Ignore,
                    MissingMemberHandling = MissingMemberHandling.Ignore
                };
                
                ProcessingResult pr = JsonConvert.DeserializeObject<ProcessingResult>(strBody, settings);

                TranscriptionRequest tr = _cmDbContext.TranscriptionRequest.Where(r => r.RequestID == EventPublicID).FirstOrDefault();

                if (string.Equals(pr.Status.ToString(), ProcessingStatus.Success.GetDisplayName()))
                {
                    List<TranscriptionResponse> trList = new List<TranscriptionResponse>();

                    //dynamic dcmJson = JsonConvert.DeserializeObject<dynamic>(pr.Data);

                    //List<InventoryJson> iList = JsonConvert.DeserializeObject<List<InventoryJson>>(dcmJson.ToString());
                    List<InventoryJson> iList = pr.Data;

                    _Ilogger.LogInformation("Inserting records in CM");

                    foreach (InventoryJson invGroup in iList)
                    {
                        foreach (Inventory inv in invGroup.Inventories)
                        {
                            var rand1 = new Random(Guid.NewGuid().GetHashCode());
                            var rand2 = new Random(Guid.NewGuid().GetHashCode());
                            var rand3 = new Random(Guid.NewGuid().GetHashCode());

                            int id1 = rand1.Next(10, 100);
                            int id2 = rand1.Next(100, 1000);
                            int id3 = rand1.Next(1000, 10000);

                            TranscriptionResponse tResp = new TranscriptionResponse();

                            tResp.ID = String.Concat(id1, "-", id2, "-", id3);
                            tResp.RequestID = EventPublicID;
                            tResp.Room = invGroup.Group;
                            tResp.AudioVerbatim = inv.Line;
                            tResp.Quantity = inv.Quantity;
                            tResp.Name = inv.Name;
                            tResp.Condition = inv.Condition;
                            tResp.Manufacturer = inv.Manufacturer;
                            tResp.Model = inv.Model;
                            tResp.Source = inv.Source;
                            tResp.Year = inv.Year;
                            tResp.UnitPrice = inv.UnitPrice;

                            _cmDbContext.TranscriptionResponse.Add(tResp);
                        }
                    }
                }

                if(pr.Status == ProcessingStatus.Error)
                {
                    tr.Status = ProcessingStatus.Error.ToString();
                    tr.Message = pr.Description;
                }
                else
                {
                    tr.Status = "Completed";
                }

                _cmDbContext.TranscriptionRequest.Update(tr);

                await _cmDbContext.SaveChangesAsync();
                _Ilogger.LogInformation("Successfully integrated with CM");


                return Ok();
            }
            catch (JsonReaderException ex)
            {
                _Ilogger.LogError(ex.ToString());
                return BadRequest(new { Error = "Transcription having invalid Json format" });
            }
            catch (Exception ex)
            {
                _Ilogger.LogError(ex.ToString());
                return BadRequest(new { Error = $"{ex.InnerException.ToString()}" });
            }
        }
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

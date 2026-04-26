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
using System.Collections.Generic;
using CS.Domain.Integration;
using CS.Domain.Integration.AdobeSign;
using static CS.Domain.Integration.AdobeSign.AdobeWebhookPayload;
using BC.NetCore.IntegrationServices.Models;
using Microsoft.IdentityModel.Tokens;
using CS.Common.Options;
using CS.CIG.Infrastructure.AdobeSign;
using System.IO;
using CS.Infrastructure.AzureStorage;

namespace CS.WebAPI.ClaimsManager
{
    [ApiVersion("1.0")]
    [ApiController]
    public class HomeController : ControllerBase
    {
        readonly ILogger _Ilogger;
        private readonly IConfiguration _configuration;

        readonly CIGDbContext _cigDbContext;
        readonly IntSvcsContext _intSvcsContext;
        readonly CIGDbService _cigDbService;
        readonly AdobeSignSettings _adobeSettings;
        readonly AzureSettings _azureSettings;
        public HomeController(IntSvcsContext intSvcsContext, CIGDbContext cigDbContext, ILogger<HomeController> ILogger, IConfiguration configuration)
        {
            _cigDbContext = cigDbContext;
            _intSvcsContext = intSvcsContext;
            _Ilogger = ILogger;
            _configuration = configuration;

            _cigDbService = new CIGDbService(cigDbContext);
            
            _adobeSettings = _configuration.GetSection("Adobe").Get<AdobeSignSettings>();
            _azureSettings = _configuration.GetSection("Azure").Get<AzureSettings>();
        }

        [HttpGet]
        [Route("api/v{version:apiVersion}/[controller]")]
        public IActionResult Index()
        {
            string? clientId = HttpContext.Request.Headers["x-adobesign-clientid"];

            _Ilogger.LogInformation($"clientId : {clientId}");

            if (string.Equals(clientId, _configuration["AdobeAppClientID"]))
            {
                _Ilogger.LogInformation($"Success!");

                Response.Headers.Add("x-adobesign-clientid", clientId);
                
                return Ok("Notification Accepted");
            }

            return BadRequest("Opps!! Illegitimate Call identified");
        }

        [HttpPost]
        [Route("api/v{version:apiVersion}/[controller]")]
        public async Task<IActionResult> PostAsync()
        {
            try
            {
                string? clientId = HttpContext.Request.Headers["x-adobesign-clientid"];

                if (string.IsNullOrEmpty(clientId))
                {
                    return BadRequest(new { Error = "Missing header : x-adobesign-clientid" });
                }

                _Ilogger.LogInformation($"clientId : {clientId}");

                if (string.Equals(clientId, _configuration["AdobeAppClientID"]))
                {
                    _Ilogger.LogInformation($"Success!");

                    Response.Headers.Add("x-adobesign-clientid", clientId);
                }
                else
                {
                    return BadRequest($"Opps!! Illegitimate Call. Received wrong x-adobesign-clientid {clientId}");
                }

                var body = Request.Body;
                var strBody = new StreamReader(body).ReadToEndAsync().Result;

                if (strBody == "")
                {
                    // Ref: https://learn.microsoft.com/en-us/aspnet/core/web-api/action-return-types?view=aspnetcore-6.0
                    return BadRequest(new { Error = "Missing Webhook response" });
                }

                _Ilogger.LogInformation($"Webhook payload : \n {strBody}");

                var settings = new JsonSerializerSettings
                {
                    NullValueHandling = NullValueHandling.Ignore,
                    MissingMemberHandling = MissingMemberHandling.Ignore
                };

                AdobeWebhookPayload? awhPayload = 
                    JsonConvert.DeserializeObject<AdobeWebhookPayload>(strBody, settings);

                AdobeSignLog asl = 
                    _cigDbContext
                        .AdobeSignLog
                        .Where(x => x.AgreementId == awhPayload.agreement.id)
                        .FirstOrDefault();

                AdobeWebhookLog awhl = new AdobeWebhookLog
                {
                    WebhookId = awhPayload.webhookId,
                    Name = awhPayload.webhookName,
                    Event = awhPayload.eventName,
                    EventDate = awhPayload.eventDate,
                    AgreementId = awhPayload.agreement.id,
                    AgreementStatus = awhPayload.agreement.status
                };

                if (asl is not null)
                {
                    awhl.AdobeSignLogId = asl.ID;

                    asl.LatestEvent = awhl.Event;
                    asl.SignStatus = awhl.AgreementStatus;

                    _cigDbContext.AdobeSignLog.Update(asl);
                }

                awhl.Payload = strBody;

                _cigDbContext.AdobeWebhookLog.Add(awhl);

                await _cigDbContext.SaveChangesAsync();

                /*if (String.Equals(asl.SignStatus, "SIGNED"))*/
                if (String.Equals(asl.LatestEvent, "AGREEMENT_ACTION_COMPLETED"))
                {
                    AdobeClient adobeClient = new AdobeClient(_adobeSettings);

                    AdobeClientReponse acr = new AdobeClientReponse();

                    /* [1] Get latest access token */

                    _Ilogger.LogInformation($"Getting token for document download");
                    acr = await adobeClient.GetLatestAccessToken(acr);

                    if (acr.IsSuccessfull)
                    {
                        _Ilogger.LogInformation($"Downloading document");
                        acr = await adobeClient.DownloadSignedAgreement(acr, awhl.AgreementId);

                        if (acr.IsSuccessfull)
                        {
                            Event? e = _cigDbContext.Event.Where(x => x.ID == asl.EventID).FirstOrDefault();

                            EventAdditionalProperties? eap =
                            _cigDbContext.EventAdditionalProperties
                            .Where(x => (x.EventID == e.ID && x.PropertyName == "FileName"))
                            .FirstOrDefault();

                            string signedFileName = string.Concat("Signed_", eap.PropertyValue);

                            /*  Ref
                             *  https://www.google.com/search?q=c%23+api+response+content-type%3A+application%2Fpdf%3Bcharset%3DUTF-8+how+to+write+to+file&sca_esv=9ac459bdbc3a9ac1&rlz=1C1CHZN_enIN921IN921&sxsrf=ADLYWIK1APvElZqW2Mq7I6_2bhUcypRFyQ%3A1732080456743&ei=SHM9Z_OKLZ6XseMPgtaYgAs&ved=0ahUKEwjzzuLCluqJAxWeS2wGHQIrBrAQ4dUDCA8&uact=5&oq=c%23+api+response+content-type%3A+application%2Fpdf%3Bcharset%3DUTF-8+how+to+write+to+file&gs_lp=Egxnd3Mtd2l6LXNlcnAiUGMjIGFwaSByZXNwb25zZSBjb250ZW50LXR5cGU6IGFwcGxpY2F0aW9uL3BkZjtjaGFyc2V0PVVURi04IGhvdyB0byB3cml0ZSB0byBmaWxlSABQAFgAcAB4AJABAJgBAKABAKoBALgBA8gBAPgBAZgCAKACAJgDAJIHAKAHAA&sclient=gws-wiz-serp
                             */
                            byte[] pdfBytes = acr.SignedAgreementContent;

                            AzureFileShareClient azFileShareClient = new AzureFileShareClient(
                                connectionString: _azureSettings.Storage.ConnectionString,
                                shareName: _azureSettings.Storage.FileStorage.AdobeSign.ShareName
                            );

                            _Ilogger.LogInformation($"Uploading {signedFileName} to Azure");
                            await azFileShareClient.UploadFileAsync(
                                directoryName: _azureSettings.Storage.FileStorage.AdobeSign.FolderName,
                                fileName: signedFileName,
                                fileBytes: pdfBytes);

                            SubscriberDTO subscriberDTO = await _cigDbService.GetSubscriberOfEvent(asl.EventID);

                            Domain.DBEntities.Integration.Client? c =
                                _intSvcsContext.Clients.Where(x => x.UserName == subscriberDTO.Code).FirstOrDefault();

                            DocumentPayload documentPayload = new DocumentPayload
                            {
                                ReferenceNumber = e.PublicId,
                                Name = signedFileName,
                                DateModified = DateTime.UtcNow,
                                ClientID = c.ClientID.ToString(),
                                Source = "AdobeSign"
                            };

                            Assignment assignment = new Assignment();
                            assignment.AssignmentID = Guid.NewGuid();
                            assignment.ReferenceID = e.PublicId;
                            assignment.ClientID = c.ClientID;

                            _intSvcsContext.Assignments.Add(assignment);

                            DocumentContent documentContent = new DocumentContent();
                            documentContent.DocumentContentID = Guid.NewGuid();
                            documentContent.AssignmentID = assignment.AssignmentID;
                            documentContent.Content = JsonConvert.SerializeObject(documentPayload);

                            _intSvcsContext.DocumentContents.Add(documentContent);

                            await _intSvcsContext.SaveChangesAsync();
                        }
                    }
                    else
                    {
                        _Ilogger.LogInformation($"Error getting token {acr.ErrorDescription}");
                    }
                }

                return Ok();
            }
            catch (JsonReaderException ex)
            {
                _Ilogger.LogError(ex.ToString());

                /* Ref : How to respond to Adobe
                 * https://opensource.adobe.com/acrobat-sign/acrobat_sign_events/index.html#how-to-respond-to-a-webhook-notification
                 * 
                 * CANNOT return this to Adobe. Can Return BadRequest ONLY if pdf response is corrupted!
                 * return BadRequest(new { Error = "Webhook request having invalid Json format" });
                 * 
                 * ToDo: Log this somewhere!
                 */

                return Ok("Notification Accepted");
            }
            catch (Exception ex)
            {
                _Ilogger.LogError(string.Concat(
                                "Error @ line # ",
                                Convert.ToInt32(ex.StackTrace.Substring(ex.StackTrace.LastIndexOf(' '))),
                                " : ",
                                ex.Message));
                /* See above */
                /*return BadRequest(new { Error = $"{ex.InnerException.ToString()}" });*/
                return Ok("Notification Accepted");
            }
        }
    }
}

using Microsoft.Azure.WebJobs;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System;
using System.IO;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using System.Net.Http;
using CS.Infrastructure.AzureStorage;
using Microsoft.Extensions.DependencyInjection;
using CS.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Text.Json.Serialization;
using Azure;
using CS.Common.Options;
using CS.Domain.DBEntities.Integration;
using System.Text;
using Newtonsoft.Json;
using System.Collections.Generic;
using CS.Domain.DBEntities.ClaimsManager;
using CS.Domain.Enums;
using CS.Domain.DTO.Integration;
using System.Diagnostics;
using Microsoft.AspNetCore.StaticFiles;

using static Microsoft.EntityFrameworkCore.DbLoggerCategory.Database;
using CS.Domain.Integration.AdobeSign;
using CS.CIG.Infrastructure.AdobeSign;
using CS.Domain.Integration;
using BC.NetCore.IntegrationServices.Models;
using CS.Infrastructure.AzureTableStorage;
using System.Reflection;
using Microsoft.AspNetCore.Mvc;
using CS.Domain.Integration.SendGrid;
using CS.Infrastructure.OutComm;
using Microsoft.Azure.Documents.SystemFunctions;
using CS.Infrastructure.Http;
using CS.Domain.Integration.Http;
using Microsoft.IdentityModel.Tokens;
using CS.Domain.Exceptions;
using SCS.Domain.Enums;
using EventLog = CS.Domain.DBEntities.Integration.EventLog;
using System.Security.Policy;
using Publisher = CS.Domain.DBEntities.Integration.Publisher;
using CS.Domain.Integration.Event;
using Azure.Storage.Blobs;
using Microsoft.AspNetCore.Http;

namespace CS.Services.eSign
{
    public class eSignFunctions
    {
        private static CIGDbService _cigDbService;
        private static AzureSettings _azureSettings;
        private static AdobeSignSettings _adobeSettings;
        private static SendGridSettings _sendGridSettings;
        private static CSAzTableStorageClient _logClient;
        
        public static async Task ProcessNotProcessedEvents(
            [TimerTrigger("0 */5 * * * *", RunOnStartup = true)] TimerInfo timerInfo,
            ExecutionContext executionContext,
            ILogger logger)
        {
            /* Ref:
             * https://github.com/Azure/azure-webjobs-sdk/issues/1980
             */
            Console.WriteLine($"Job started at IST : {TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("India Standard Time"))}!");

            /* Ref
             * https://stackoverflow.com/questions/18485469/how-can-i-retrieve-the-namespace-to-a-string-c-sharp
             */
            
            string logSource =
                string.Concat(
                    System.Reflection.Assembly.GetExecutingAssembly().EntryPoint.DeclaringType.Namespace
                    , ":"
                    , executionContext.FunctionName);
            
            string logId = executionContext.InvocationId.ToString();

            var config = new ConfigurationBuilder()
                    .SetBasePath(Directory.GetCurrentDirectory())
                    .AddJsonFile("appsettings.json", true, true)
                    .AddEnvironmentVariables()
                    .Build();

            _azureSettings = config.GetSection("Azure").Get<AzureSettings>();
            _adobeSettings = config.GetSection("Adobe").Get<AdobeSignSettings>();
            _sendGridSettings = config.GetSection("SendGrid").Get<SendGridSettings>();

            PublisherDTO publisherDTO = null;

            _logClient = new CSAzTableStorageClient(
                storageUri: _azureSettings.Storage.AccountUri,
                accountName: _azureSettings.Storage.AccountName,
                storageAccountKey: _azureSettings.Storage.AccountKey,
                methodName: logSource, contextId: logId);

            var connection = _azureSettings.SQLDatabase.ConnectionString;
            
            var sp = new ServiceCollection()
                    .AddDbContext<CIGDbContext>(x => x.UseSqlServer(connection))
                    .AddDbContext<IntSvcsContext>(x => x.UseSqlServer(connection))
                    .BuildServiceProvider();
            
            var _cigDBContext = sp.GetService<CIGDbContext>();
            IntSvcsContext _intSvcsContext = sp.GetService<IntSvcsContext>();
            _cigDbService = new CIGDbService(_cigDBContext);

            var eSignRequests = 
                (
                    from et in _cigDBContext.EventType
                    join e in _cigDBContext.Event on et.ID equals e.EventTypeID
                    where et.Code == config["eventType"]
                    where e.IsProcessed == false
                    select new
                    {
                        e.ID,
                        e.PublicId,
                        e.PublisherID
                    }
                ).ToList();

            await _logClient.LogServiceProgressAsync("", $"Total requests to process {eSignRequests.Count}");

            AdobeClient adobeClient = new AdobeClient(_adobeSettings);

            foreach (var eSignRequest in eSignRequests)
            {
                AdobeClientReponse acr = new AdobeClientReponse();

                try
                {
                    await _logClient.LogServiceProgressAsync(eSignRequest.PublicId, $"Started Processing");

                    publisherDTO = await _cigDbService.GetPublisherDTO(eSignRequest.PublicId);

                    CSHttpClient csHttpClient = new CSHttpClient();

                    List<EventAdditionalProperties> eaps =
                    _cigDBContext.EventAdditionalProperties
                    .Where(x => x.EventID == eSignRequest.ID)
                    .ToList();

                    string fileName = eaps
                        .Where(x => x.PropertyName == "FileName")
                        .Select(y => y.PropertyValue)
                        .FirstOrDefault();

                    string emailId = eaps
                        .Where(x => x.PropertyName == "EmailId")
                        .Select(y => y.PropertyValue)
                        .FirstOrDefault();

                    string documentType = eaps
                        .Where(x => x.PropertyName == "DocumentType")
                        .Select(y => y.PropertyValue)
                        .FirstOrDefault();

                    await _logClient.LogServiceProgressAsync(
                        eventPublicId: eSignRequest.PublicId,
                        logMessage: $"Sending {fileName} (type:{documentType}) to {emailId}");

                    /* [1] Fetch document from azure storage */

                    AzureFileShareClient azFileShareClient =
                        new AzureFileShareClient(
                            accountName: _azureSettings.Storage.AccountName,
                            accountKey: _azureSettings.Storage.AccountKey,
                            shareName: _azureSettings.Storage.FileStorage.AdobeSignFolder.Name);

                    await _logClient.LogServiceProgressAsync(eSignRequest.PublicId, $"Document download: Initiated");

                    ByteArrayContent documentStream = await azFileShareClient.GetPdfStream(
                                directoryName: _azureSettings.Storage.FileStorage.AdobeSignFolder.BTSWorkAuthZDirectory,
                                fileName: fileName);

                    await _logClient.LogServiceProgressAsync(eSignRequest.PublicId, $"Document download: Success");

                    /* [2] Get latest access token */

                    await _logClient.LogServiceProgressAsync(eSignRequest.PublicId, $"Access Token: Fetching");
                    acr = await adobeClient.GetLatestAccessToken(acr);
                    if (!acr.IsSuccessfull)
                    {
                        await _logClient.LogServiceProgressAsync(
                            eSignRequest.PublicId,
                            $"Upload document: Error -> {acr.ErrorDescription}");
                        return;
                    }

                    await _logClient.LogServiceProgressAsync(eSignRequest.PublicId, $"Access token: Success");

                    /* [3] Upload document */

                    await _logClient.LogServiceProgressAsync(eSignRequest.PublicId, $"Upload document: Initiated");
                    acr = await adobeClient.PostTransientDocument(fileName, documentStream, acr);
                    if (!acr.IsSuccessfull)
                    {
                        await _logClient.LogServiceProgressAsync(
                            eSignRequest.PublicId,
                            $"Upload document: Error -> {acr.ErrorDescription}");
                    }

                    await _logClient.LogServiceProgressAsync(eSignRequest.PublicId, $"Upload document: Success");

                    /* [4] Post Agreement */

                    await _logClient.LogServiceProgressAsync(eSignRequest.PublicId, $"Send agreement: Initiated");
                    acr = await adobeClient.PostAgreement(fileName, emailId, acr.DocumentUploadedId, documentType, acr);
                    if (!acr.IsSuccessfull)
                    {
                        await _logClient.LogServiceProgressAsync(
                            eSignRequest.PublicId,
                            $"Send agreement: Error -> {acr.ErrorDescription}");
                    }

                    await _logClient.LogServiceProgressAsync(eSignRequest.PublicId, $"Send agreement: Success");

                    /* [5] Create Webhook */

                    await _logClient.LogServiceProgressAsync(eSignRequest.PublicId, $"Create Webhook: Initiated");
                    acr = await adobeClient.CreateWebhook(acr.AgreementSentId, config["CSWebhook4Adobe"], acr);
                    if (!acr.IsSuccessfull)
                    {
                        await _logClient.LogServiceProgressAsync(
                            eSignRequest.PublicId,
                            $"Create Webhook: Error -> {acr.ErrorDescription}");
                    }
                    else
                        await _logClient.LogServiceProgressAsync(eSignRequest.PublicId, $"Create Webhook: Success");

                    /* [6] Mark eSignRequest completed */

                    await _logClient.LogServiceProgressAsync(eSignRequest.PublicId, $"Set event to Processed: Initiated");
                    Domain.DBEntities.Integration.EventLog el = await _cigDbService.LogEventProcessing(
                        eventId: eSignRequest.ID,
                        isSuccessful: true,
                        error: "",
                        outboundPayload: "");
                    await _logClient.LogServiceProgressAsync(eSignRequest.PublicId, $"Set event to Processed: Success");

                    /* [7] Log AdobeSign response */

                    await _logClient.LogServiceProgressAsync(eSignRequest.PublicId, $"Log AdobeSign result: Initiated");
                    AdobeSignLog asl = await _cigDbService.LogAdobeSignResult(eSignRequest.PublicId, documentType, emailId, acr);
                    await _logClient.LogServiceProgressAsync(eSignRequest.PublicId, $"Log AdobeSign result: Success");

                    /* [7] Notify publisher */

                    CSHttpResponse csHttpResponse = await CallbackPublisher(
                        eSignRequest.ID, eSignRequest.PublicId, acr.IsSuccessfull, null, publisherDTO);

                    CSSendGridResponse csSendGridResponse = await EmailPublisher(
                        eSignRequest.ID, emailId, fileName, acr.IsSuccessfull, eSignRequest.PublicId, publisherDTO);
                }
                catch (CSFileDownloadException ex)
                {
                    EventLog el = await _cigDbService.SetEventToError(eSignRequest.ID, "", ex.ErrorDescription);

                    CSEventError csEventError = new CSEventError()
                    {
                        ErrorType = AdobeClientErrorType.DocumentDownloadError.ToString(),
                        ErrorDescription = ex.ErrorDescription
                    };

                    CSHttpResponse csHttpResponse = await CallbackPublisher(
                        eSignRequest.ID, eSignRequest.PublicId, acr.IsSuccessfull, csEventError, publisherDTO);
                }
                catch (Exception ex)
                {
                    acr.IsSuccessfull = false;
                    acr.Error = AdobeClientErrorType.UnknownError;
                    acr.ErrorDescription =
                        string.Concat(
                                "General exception @ line # ",
                                Convert.ToInt32(ex.StackTrace.Substring(ex.StackTrace.LastIndexOf(' '))),
                                " : ",
                                ex.Message);

                    await _logClient.LogServiceProgressAsync(eSignRequest.PublicId, $"Error: {acr.ErrorDescription}");

                    EventLog el = await _cigDbService.LogEventProcessing(
                                   eventId: eSignRequest.ID,
                                   isSuccessful: false,
                                   error: acr.ErrorDescription,
                                   outboundPayload: "");
                }
            }
        }
        public static async Task<CSHttpResponse> CallbackPublisher(
            int eventId, string eventPublicId,
            Boolean acrIsSuccessfull, CSEventError csEventError, PublisherDTO p)
        {
            CSHttpClient csHttpClient = new CSHttpClient();
            CSHttpRequest csHttpRequest = new CSHttpRequest();
            CSHttpResponse csHttpResponse = null;

            if (!(p is null))
            {
                if ((!acrIsSuccessfull && (bool)p.NotifyOnlyErrors)
                    ||
                    (!(bool)p.NotifyOnlyErrors))
                {
                    if (!string.IsNullOrEmpty(p.Url))
                    {
                        await _logClient.LogServiceProgressAsync(eventPublicId, $"Callback publisher: Initiated");

                        CSEventResponse csEventResponse = new CSEventResponse();
                        csEventResponse.IsSuccessfull = acrIsSuccessfull;
                        csEventResponse.EventPublicID = eventPublicId;
                        csEventResponse.Error = !(csEventError is null)? csEventError : null;

                        csHttpRequest.Payload = JsonConvert.SerializeObject(csEventResponse);
                        csHttpRequest.Url = p.Url;

                        csHttpResponse = await csHttpClient.PostJsonAsync(csHttpRequest);

                        if (!csHttpResponse.IsSuccessfull)
                        {
                            await _logClient.LogServiceProgressAsync(
                                eventPublicId,
                                $"Callback publisher: Error : {csHttpResponse.ErrorDescription}");

                            await _cigDbService.NewEventLog(
                                       eventId: eventId,
                                       isSuccessful: false,
                                       error: csHttpResponse.ErrorDescription,
                                       outboundPayload: "");
                        }
                        else
                        {
                            await _logClient.LogServiceProgressAsync(
                                csEventResponse.EventPublicID, $"Callback publisher: Success");
                        }
                    }
                }
            }

            return csHttpResponse;
        }
        public static async Task<CSSendGridResponse> EmailPublisher(
            int eventId,
            string emailId, string fileName, Boolean acrIsSuccessfull, string eventPublicID, PublisherDTO p)
        {
            CSSendGridResponse csSendGridResponse = null;

            if (!(p is null))
            {
                if ((!acrIsSuccessfull && (bool)p.NotifyOnlyErrors)
                    ||
                    (!(bool)p.NotifyOnlyErrors))
                {
                    if (!string.IsNullOrEmpty(p.NotificationEmail))
                    {
                        await _logClient.LogServiceProgressAsync(eventPublicID, $"Send email: Initiated");

                        CSSendGridClient csSendGridClient =
                            new CSSendGridClient(_sendGridSettings.ApiKey);

                        CSSendGridRequest csSendGridRequest = new CSSendGridRequest();
                        csSendGridRequest.FromEmail =
                            new MailMetaData
                            {
                                EmailId = $"{_sendGridSettings.FromEmailId}",
                                DisplayName = $"{_sendGridSettings.DisplayName}"
                            };
                        csSendGridRequest.ToEmails.Add(new MailMetaData { EmailId = $"{p.NotificationEmail}" });
                        csSendGridRequest.EmailSubject = $"Document {fileName} out for eSignature";
                        csSendGridRequest.PlainTextBody = $"Hello! {fileName} has been successfully sent to {emailId} for eSignature.";

                        csSendGridResponse = await csSendGridClient.SendSimpleEmail(csSendGridRequest);

                        if (!csSendGridResponse.IsSuccessfull)
                        {
                            await _logClient.LogServiceProgressAsync(
                                eventPublicID,
                                $"Send email: Error : {csSendGridResponse.ErrorDescription}");

                            await _cigDbService.NewEventLog(
                                       eventId: eventId,
                                       isSuccessful: false,
                                       error: csSendGridResponse.ErrorDescription,
                                       outboundPayload: "");
                        }
                        else
                        {
                            await _logClient.LogServiceProgressAsync(
                                eventPublicID, $"Send email: Success");
                        }
                    }
                }
            }

            return csSendGridResponse;
        }
    }
}

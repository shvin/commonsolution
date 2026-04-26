using Azure;
using CS.Common.Options;
using CS.Domain.DBEntities.Integration;
using CS.Domain.DTO.Integration;
using CS.Infrastructure.AzureOpenAI;
using CS.Infrastructure.AzureTableStorage;
using CS.Infrastructure.Database;
using FFMpegCore.Pipes;
using FFMpegCore;
using Microsoft.Azure.WebJobs;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OpenAI.Audio;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
//using CS.Infrastructure.AzureStorage;
using Azure.AI.OpenAI;
using Newtonsoft.Json.Linq;
using CS.Infrastructure.Http;
using System.Net.Http;
//using Azure.Storage.Blobs;
using System.Diagnostics;
using CS.Domain.Enums;
using CS.Domain.Integration.AzureOpenAI;
using Newtonsoft.Json;
using CS.Domain.Integration.Http;
using CS.Domain.Integration.Event;
using Microsoft.AspNetCore.Http;
using CS.Domain.Exceptions;
using CS.Domain.Integration.AdobeSign;
using EventLog = CS.Domain.DBEntities.Integration.EventLog;
using System.ClientModel;
using System.ClientModel.Primitives;
using CS.CIG.Infrastructure.AzureOpenAI;
//using CS.Domain.DBEntities.ClaimsManager;
using CS.Domain.Utilities.JsonUtils;
using CS.Domain.Integration.SaaS;
using SCS.Domain.Enums;
using InventoryLine = CS.Domain.DBEntities.ClaimsAssistant.InventoryLine;
using CS.Domain.DBEntities.ClaimsAssistant;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Documents.ChangeFeedProcessor.Logging;
using Microsoft.Identity.Client;
using CS.Infrastructure.LLM;

namespace CS.Services.Transcription
{
    public class AudioTranscriptionFunctions
    {
        private static AzureSettings _azureSettings;
        private static SendGridSettings _sendGridSettings;
        private static CIGDbContext _cigDbContext;
        private static CIGDbService _cigDbService;
        private static CSAzOaiWhisperClient transcribeClient;
        private static CSInfraCommon csInfraCommon;
        private static CSAzOaiTranscriptionReponse otr;
        private static CSAzOaiClient csAzOaiClient;
        private static AudioTranscriptionResult atr;
        private static List<InventoryJson> invJson;
        private static Event e;
        public static async Task ProcessNewRequests(
            [TimerTrigger("0 */1 * * * *", RunOnStartup = true)] TimerInfo timerInfo,
        ExecutionContext executionContext,
            ILogger logger)
        {
            DateTime istDateTime =
                TimeZoneInfo.ConvertTimeFromUtc(
                    DateTime.UtcNow,
                    TimeZoneInfo.FindSystemTimeZoneById("India Standard Time"));
            Console.WriteLine($"Transcription Job started at IST : {istDateTime}!");

            string logSource =
                string.Concat(
                    System.Reflection.Assembly.GetExecutingAssembly().EntryPoint.DeclaringType.Namespace
                    , ":"
                    , executionContext.FunctionName);

            string logId = executionContext.InvocationId.ToString();

            DateTime centuryBegin = new DateTime(2001, 1, 1);
            DateTime currentDate = DateTime.Now;

            long elapsedTicks = currentDate.Ticks - centuryBegin.Ticks;

            var randomPublicId = new RandomPublicId();
            string rKey = string.Concat(elapsedTicks.ToString(), ":", Guid.NewGuid().ToString());

            var config = new ConfigurationBuilder()
                    .SetBasePath(Directory.GetCurrentDirectory())
                    .AddJsonFile("appsettings.json", true, true)
                    .AddEnvironmentVariables()
                    .Build();

            _azureSettings = config.GetSection("Azure").Get<AzureSettings>();
            _sendGridSettings = config.GetSection("SendGrid").Get<SendGridSettings>();

            csInfraCommon = new CSInfraCommon(_azureSettings, logSource, logId);
            csAzOaiClient = new CSAzOaiClient(_azureSettings);
            transcribeClient = new CSAzOaiWhisperClient(_azureSettings, csInfraCommon);

            string promptDirectory = _azureSettings.Storage.FileStorage.ClaimsGenieFolder.PromptDirectory.Name;

            PublisherDTO publisherDTO = null;
            otr = new CSAzOaiTranscriptionReponse();
            SystemTextJsonUseCase systemTextJsonUseCase = new SystemTextJsonUseCase();

            var connection = _azureSettings.SQLDatabase.ConnectionString;

            var sp = new ServiceCollection()
                    .AddDbContext<CIGDbContext>(x => x.UseSqlServer(connection))
                    .BuildServiceProvider();

            _cigDbContext = sp.GetService<CIGDbContext>();
            _cigDbService = new CIGDbService(_cigDbContext);

            string callbackUri = string.Empty;
            SubscriberDTO subscriberDTO = null;

            var transcriptionRequests =
                (
                    from et in _cigDbContext.EventType
                    join e in _cigDbContext.Event on et.ID equals e.EventTypeID
                    join wkf in _cigDbContext.Workflow on e.WorkflowID equals wkf.ID
                    where et.Code == config["TranscriptionEventTypeCode"]
                    where e.IsProcessed == false
                    select new
                    {
                        e.ID,
                        e.PublicId,
                        e.Payload,
                        e.PublisherID,
                        e.WorkflowID,
                        wkf.Code
                    }
                ).ToList();

            await csInfraCommon.LogServiceProgressAsync("", $"Total requests to process {transcriptionRequests.Count}");

            foreach (var e in transcriptionRequests)
            {
                string eventPublicId = e.PublicId;

                #region Main Try
                try
                {
                    await csInfraCommon.LogServiceProgressAsync(e.PublicId, $"Started Processing");
                    await csInfraCommon.LogServiceProgressAsync(
                        rKey, eventPublicId, 
                        Enum.GetNames<InventoryTranscriptionWorkflowStep>().Length, 
                        0);

                    string publisherCode = _cigDbService.GetEventPublisher(eventPublicId);

                    /* TBD
                     * Pub-Sub is complex. Hence, for now, picking Uri from app settings
                    */
                    if (publisherCode.Contains("genpact.claimsmanager.opsportal"))
                        callbackUri = config["CallbackUri_CM"];
                    
                    if (publisherCode.Contains("claimsgenie"))
                        callbackUri = config["CallbackUri_CG"];

                    /*subscriberDTO = await _cigDbService.GetSubscriberOfEvent(eventPublicId);
                    if (subscriberDTO is not null)
                        callbackUri = $"{subscriberDTO.BaseUrl}{subscriberDTO.Path}{e.PublicId}";*/

                    //var jo = JObject.Parse(e.Payload);

                    string fileName = _cigDbContext.EventAdditionalProperties
                        .Where(r => r.EventID == e.ID)
                        .FirstOrDefault().PropertyValue;

                    if (string.Equals(e.Code, WorkflowType.AUDIOTRANSCRIPTION.ToString()))
                    {
                        atr = await ExtractTextFromAudio(rKey, eventPublicId, fileName, e.ID);
                    }

                    #region 4: Transform & Store in AIProcessingResults for ClaimsGENIE WebMVC
                    
                    var joResponseItems = JsonConvert.SerializeObject(invJson);

                    if (!systemTextJsonUseCase.IsValid(joResponseItems))
                        throw new Exception(message: "Invalid JSON!");

                    Boolean result = 
                        await SendJson2Subscriber(
                            rKey, e.ID ,eventPublicId, 
                            $"https://cs-webapi-ca-dta.azurewebsites.net/api/v1.0/inventory/" /*callbackUri*/,
                            atr.Text, otr.ItemLinesFromAudio, otr.ItemLinesHtml, joResponseItems);

                    await csInfraCommon.LogServiceProgressAsync(eventPublicId, $"Post-Processing : Transforming JSON");

                    var settings = new JsonSerializerSettings
                    {
                        NullValueHandling = NullValueHandling.Ignore,
                        MissingMemberHandling = MissingMemberHandling.Ignore
                    };

                    List<InventoryJson> iList = JsonConvert.DeserializeObject<List<InventoryJson>>(joResponseItems);
                    List<Inventory> oList = new List<Inventory>();
                    
                    foreach (InventoryJson invGroup in iList)
                        foreach (Inventory inv in invGroup.Inventories)
                            oList.Add(inv);

                    dynamic uiJson = new { Items = oList };

                    await csInfraCommon.LogServiceProgressAsync(eventPublicId, $"Post-Processing : Storing JSON");
                    await _cigDbService.LogInventoryTranscription(
                        e.ID, atr.Text, otr.ItemLinesFromAudio, otr.ItemLinesHtml, JsonConvert.SerializeObject(uiJson));

                    #endregion

                    await csInfraCommon.LogServiceProgressAsync(eventPublicId, $"Post-Processing : Setting event to Completed");
                    EventLog el = await _cigDbService.LogEventProcessing(
                        eventId: e.ID,
                        isSuccessful: true,
                        error: "",
                        outboundPayload: joResponseItems);
                }
                #endregion

                #region Catch
                catch (CSTranscriptionException tex)
                {
                    await csInfraCommon.LogServiceProgressAsync(
                        eventPublicId,
                        $"{tex.ErrorType} @ {tex.ErrorSource}." +
                        $" Details: {tex.ErrorDescription}");

                    EventLog el =
                        await _cigDbService.SetEventToError(
                            e.ID,
                            tex.ErrorType,
                            string.Concat(tex.ErrorType, " : ", tex.ErrorDescription));

                    CSEventError csEventError = new CSEventError()
                    {
                        ErrorType = tex.ErrorType.ToString(),
                        ErrorDescription = tex.ErrorDescription
                    };

                    // TBD later
                    /*CSHttpResponse csHttpResponse =
                        await csInfraCommon.CallbackPublisher(
                            e.ID, e.PublicId,
                            otr.IsSuccessfull, csEventError, publisherDTO);*/
                    
                    if (!string.IsNullOrEmpty(callbackUri))
                    {
                        await csInfraCommon.LogServiceProgressAsync(eventPublicId, $"Initiated : Sending response to subscriber");

                        CSHttpClient csHttpClient = new CSHttpClient();
                        CSHttpRequest csHttpRequest = new CSHttpRequest();
                        CSHttpResponse csHttpResponse = null;

                        ProcessingResult pr = new ProcessingResult();
                        pr.Status = ProcessingStatus.Error;
                        pr.Description = tex.ErrorType;

                        csHttpRequest.Payload = JsonConvert.SerializeObject(pr);
                        csHttpRequest.Url = $"{callbackUri}{e.PublicId}";

                        csHttpResponse = await csHttpClient.PostJsonAsync(csHttpRequest);

                        if (!csHttpResponse.IsSuccessfull)
                        {
                            await csInfraCommon.LogServiceProgressAsync(
                                eventPublicId,
                                $"Success   : Sending error to subscriber: {csHttpResponse.ErrorDescription}");

                            await _cigDbService.NewEventLog(
                                eventPublicId: eventPublicId,
                                isSuccessful: false,
                                error: csHttpResponse.ErrorDescription,
                                outboundPayload: "");
                        }
                        else
                        {
                            await csInfraCommon.LogServiceProgressAsync(eventPublicId, $"Success   : Sending response to subscriber");
                        }
                    }
                    
                }
                catch (Exception ex)
                {
                    await csInfraCommon.LogServiceProgressAsync(eventPublicId, $"Error while processing event {eventPublicId} : {ex.Message} at line # {Convert.ToInt32(ex.StackTrace.Substring(ex.StackTrace.LastIndexOf(' ')))}");

                    EventLog el = await _cigDbService.LogEventProcessing(
                        eventId: e.ID,
                        isSuccessful: false,
                        error: string.Concat(
                            "Error @ line # ",
                            Convert.ToInt32(ex.StackTrace.Substring(ex.StackTrace.LastIndexOf(' '))),
                            " : ",
                            ex.Message),
                        outboundPayload: "");

                    if (subscriberDTO is not null)
                    {
                        ProcessingResult pr = new ProcessingResult();
                        pr.Status = ProcessingStatus.Error;
                        pr.Description = string.Concat(
                            "Error @ line # ",
                            Convert.ToInt32(ex.StackTrace.Substring(ex.StackTrace.LastIndexOf(' '))),
                            " : ",
                            ex.Message);

                        HttpClient _httpClient = new HttpClient();

                        var httpContent =
                            new StringContent(
                                JsonConvert.SerializeObject(pr),
                                Encoding.UTF8,
                                "application/json");

                        await csInfraCommon.LogServiceProgressAsync(eventPublicId, $"Posting error to {callbackUri}{e.PublicId}");

                        var httpResponse = await _httpClient.PostAsync(
                            $"{callbackUri}{e.PublicId}",
                            httpContent);

                        string responseContentStreamAssignment = await httpResponse.Content.ReadAsStringAsync();
                        if (httpResponse.IsSuccessStatusCode != true)
                        {
                            //
                        }
                        else
                        {
                            //
                        }
                    }
                }
                #endregion
            }
        }

        /* Extract text from audio */
        private static async Task<AudioTranscriptionResult> ExtractTextFromAudio(
            string rKey, string eventPublicId, string fileName, int eventId)
        {
            AudioTranscriptionResult atr = 
                await transcribeClient.ProcessAudioFile(eventPublicId, fileName);

            if (!atr.IsSuccessfull)
            {
                await csInfraCommon.LogServiceProgressAsync(eventPublicId, $"Failure : Transcribing");

                throw new CSTranscriptionException(
                    message: "", innerException: null,
                    errorSource: "ProcessAudioFile",
                    errorType: CSAzOaiTranscriptionErrorType.Audio2TextError.ToString(),
                    errorDescription: atr.Error,
                    eventPublicId: eventPublicId);
            }
            else
            {
                await csInfraCommon.LogServiceProgressAsync(
                        rKey, eventPublicId,
                        Enum.GetNames<InventoryTranscriptionWorkflowStep>().Length,
                        (int)InventoryTranscriptionWorkflowStep.Audio2Text);

                await _cigDbService.SetEventWorkflow(
                    eventId, (int)InventoryTranscriptionWorkflowStep.Audio2Text);

                return atr;
            }                
        }
        private static async Task<Boolean> SendJson2Subscriber(
            string rKey, int eventID, string eventPublicId, string callbackUri, string textResponse, string textFormatted, string htmlFormatted, string joResponseItems)
        {
            /* TBD
             * Pub-Sub is complex. Hence, for now, reverting back to old logic 
            */

            List<InventoryJson> iList = JsonConvert.DeserializeObject<List<InventoryJson>>(joResponseItems);
            List<Inventory> oList = new List<Inventory>();

            foreach (InventoryJson invGroup in iList)
                foreach (Inventory inv in invGroup.Inventories)
                    oList.Add(inv);

            dynamic uiJson = new { Items = oList };

            InventoryHeader iHeader = _cigDbContext.InventoryHeader.Where(x => x.EventID == eventID).FirstOrDefault();
            iHeader.Status = "Transcription Review";
            iHeader.TextResult = textResponse;
            iHeader.FormattedTextResult = textFormatted;
            iHeader.FormattedHtmlResult = htmlFormatted;
            iHeader.JsonResult = JsonConvert.SerializeObject(uiJson);

            _cigDbContext.InventoryHeader.Update(iHeader);
            
            var randomPublicId = new RandomPublicId();
            foreach (InventoryJson invGroup in iList)
            {
                foreach (Inventory inv in invGroup.Inventories)
                {
                    InventoryLine iLine = new InventoryLine();

                    iLine.PublicId = randomPublicId.generate("GEN");

                    iLine.InventoryHeaderID = iHeader.ID;
                    iLine.Room = invGroup.Group;
                    
                    if (int.TryParse(inv.Quantity, out int invQuantity))
                        iLine.OriginalItemQuantityLost = invQuantity;
                    else
                        iLine.OriginalItemQuantityLost = 0;

                    iLine.Transcription = inv.Line;
                    iLine.OriginalItemDescription = inv.Name;
                    iLine.OriginalItemCondition = inv.Condition;
                    iLine.OriginalItemBrandManufacturer = inv.Manufacturer;
                    iLine.OriginalItemModel = inv.Model;
                    iLine.OriginalItemVendor = inv.Source;

                    if (double.TryParse(inv.UnitPrice, out double invUnitPrice))
                        iLine.OriginalItemStatedCost = invUnitPrice;
                    else
                        iLine.OriginalItemStatedCost = 0.0;

                    _cigDbContext.InventoryLine.Add(iLine);
                }
            }

            await _cigDbContext.SaveChangesAsync();
            
            return true;

            /*if (*//*subscriberDTO is not null && *//*joResponseItems != null && !string.IsNullOrEmpty(callbackUri))
            {
                await csInfraCommon.LogServiceProgressAsync(eventPublicId, $"Initiated : Sending response to subscriber");

                CSHttpClient csHttpClient = new CSHttpClient();
                CSHttpRequest csHttpRequest = new CSHttpRequest();
                CSHttpResponse csHttpResponse = null;

                ProcessingResult pr = new ProcessingResult();
                pr.Status = ProcessingStatus.Success;
                pr.AudioText = textResponse;
                pr.FormattedText = textFormatted;
                pr.FormattedHtml = htmlFormatted;
                pr.Data = JsonConvert.DeserializeObject<List<InventoryJson>>(joResponseItems);

                csHttpRequest.Payload = JsonConvert.SerializeObject(pr);
                csHttpRequest.Url = $"{callbackUri}{eventPublicId}";

                csHttpResponse = await csHttpClient.PostJsonAsync(csHttpRequest);

                if (!csHttpResponse.IsSuccessfull)
                {
                    await csInfraCommon.LogServiceProgressAsync(
                        eventPublicId,
                        $"Success   : Sending response to subscriber: {csHttpResponse.ErrorDescription}");

                    await _cigDbService.NewEventLog(
                        eventPublicId: eventPublicId,
                        isSuccessful: false,
                        error: csHttpResponse.ErrorDescription,
                        outboundPayload: "");
                }
                else
                {
                    await csInfraCommon.LogServiceProgressAsync(eventPublicId, $"Success   : Sending response to subscriber");
                }
            }
            return true;*/
        }
    }
}
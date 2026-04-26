using CS.Domain.DBEntities.ClaimsAssistant;
using CS.Domain.DBEntities.Integration;
using CS.Domain.DBEntities.OLD;
using CS.Domain.DBEntities.SaaS;
using CS.Domain.DTO.Integration;
using CS.Domain.Enums;
using CS.Domain.Integration.AdobeSign;
using CS.Domain.Integration.AzureOpenAI;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Diagnostics.Tracing;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using InventoryLine = CS.Domain.DBEntities.ClaimsAssistant.InventoryLine;

namespace CS.Infrastructure.Database
{
    public class CIGDbService
    {
        private readonly CIGDbContext _cigDbcontext;

        public CIGDbService(CIGDbContext cigDbcontext)
        {
            _cigDbcontext = cigDbcontext;
        }
        public async Task<Event> LogEvent(
            string pubPrefix, string evPrefix, int eventTypeId, int publisherId, EventDTO eventDto)
        {
            string eventPrefix = "EV";

            if (!String.IsNullOrEmpty(pubPrefix))
            {
                if (!String.IsNullOrEmpty(evPrefix))
                {
                    eventPrefix = string.Concat(pubPrefix, "-", evPrefix);
                }
                else
                {
                    eventPrefix = pubPrefix;
                }
            }

            var randomPublicId = new RandomPublicId();
            string evPublicId = randomPublicId.generate(eventPrefix);

            var e = new Event();

            e.PublicId = evPublicId;
            e.EventTypeID = eventTypeId;
            e.PublisherID = publisherId;

            e.IntegrationRefNumber = eventDto.IntegrationRefNumber;
            e.PolicyNumber = eventDto.PolicyNumber;
            e.ClaimNumber = eventDto.ClaimNumber;
            e.ServiceRequestNumber = eventDto.ServiceRequestNumber;
            e.CarrierName = eventDto.CarrierName;
            e.TPAName = eventDto.TPAName;
            e.InsuredFullName = eventDto.InsuredFullName;

            e.Payload = JsonConvert.SerializeObject(eventDto.EventPayload);

            EventAdditionalProperties eap = new EventAdditionalProperties();
            eap.PropertyName = eventDto.CustomProperties[0].PropertyName;
            eap.PropertyValue = eventDto.CustomProperties[0].PropertyValue;

            eap.Event = e;            

            _cigDbcontext.EventAdditionalProperties.Add(eap);

            await _cigDbcontext.SaveChangesAsync();

            return e;
        }
        public async Task<Event> LogAmazonSearchEvent(
            string pubPrefix, string evPrefix, int eventTypeId, int publisherId, dynamic data, EventDTO eventDto)
        {
            string eventPrefix = "EV";

            string userName = data?.requestorEmailId;

            if (!String.IsNullOrEmpty(pubPrefix))
            {
                if (!String.IsNullOrEmpty(evPrefix))
                {
                    eventPrefix = string.Concat(pubPrefix, "-", evPrefix);
                }
                else
                {
                    eventPrefix = pubPrefix;
                }
            }

            var randomPublicId = new RandomPublicId();
            string evPublicId = randomPublicId.generate(eventPrefix);

            ApplicationUser? au =
                _cigDbcontext.ApplicationUser
                .Where(u => u.UserName == userName)
                .FirstOrDefault();

            var e = new Event();

            e.PublicId = evPublicId;
            e.EventTypeID = eventTypeId;
            e.PublisherID = publisherId;

            e.IntegrationRefNumber = eventDto.IntegrationRefNumber;
            e.OrganizationID = au.OrganizationID;
            e.Payload = JsonConvert.SerializeObject(eventDto.EventPayload);

            EventAdditionalProperties eap = new EventAdditionalProperties();
            eap.PropertyName = eventDto.CustomProperties[0].PropertyName;
            eap.PropertyValue = eventDto.CustomProperties[0].PropertyValue;

            eap.Event = e;            

            _cigDbcontext.EventAdditionalProperties.Add(eap);

            await _cigDbcontext.SaveChangesAsync();

            return e;
        }
        public async Task<Event> LogEsignEvent(
            string pubPrefix, string evPrefix, int eventTypeId, int publisherId, dynamic data)
        {
            string eventPrefix = "EV";

            if (!String.IsNullOrEmpty(pubPrefix))
            {
                if (!String.IsNullOrEmpty(evPrefix))
                {
                    eventPrefix = string.Concat(pubPrefix, "-", evPrefix);
                }
                else
                {
                    eventPrefix = pubPrefix;
                }
            }

            var randomPublicId = new RandomPublicId();
            string evPublicId = randomPublicId.generate(eventPrefix);

            var e = new Event();

            e.PublicId = evPublicId;
            e.EventTypeID = eventTypeId;
            e.PublisherID = publisherId;

            e.Payload = JsonConvert.SerializeObject(data);

            _cigDbcontext.Event.Add(e);

            await _cigDbcontext.SaveChangesAsync();

            List<EventAdditionalProperties> eapList = new List<EventAdditionalProperties>();

            eapList.Add(new EventAdditionalProperties { EventID = e.ID, PropertyName = "FileName", PropertyValue = data?.documentName });
            eapList.Add(new EventAdditionalProperties { EventID = e.ID, PropertyName = "EmailId", PropertyValue = data?.signerEmailId });
            eapList.Add(new EventAdditionalProperties { EventID = e.ID, PropertyName = "DocumentType", PropertyValue = data?.documentType });

            _cigDbcontext.EventAdditionalProperties.AddRange(eapList);

            await _cigDbcontext.SaveChangesAsync();

            return e;
        }
        public async Task<(bool IsCreated, string response)> CreatePlan(Plan plan)
        {
            try
            {
                Plan? existingP = _cigDbcontext.Plan.Where(u => u.Code == plan.Code).FirstOrDefault();

                if (existingP is not null)
                    return (false, "Plan with same Code exists");

                var randomPublicId = new RandomPublicId();
                string planPublicId = randomPublicId.generate("pln");

                var newPlan = new Plan()
                {
                    PublicId = planPublicId,
                    Code = plan.Code,
                    Description = plan.Description,
                    PriceInUSD = plan.PriceInUSD
                };

                _cigDbcontext.Plan.Add(newPlan);

                await _cigDbcontext.SaveChangesAsync();

                return (true, newPlan.PublicId);
            }
            catch (Exception ex)
            {
                return (false, ex.Message);
            }            
        }
        public async Task<(bool IsCreated, string response)> CreateWorkflow(string planPublicId, string code, string? description)
        {
            try
            {
                Plan? p = _cigDbcontext.Plan.Where(u => u.PublicId == planPublicId).FirstOrDefault();

                if (p is null)
                    return (false, $"No plan found with PublicId: {planPublicId}");

                Workflow? existingWf = 
                    _cigDbcontext.Workflow.Where(u => u.Code == code && u.PlanId == p.ID).FirstOrDefault();

                if (existingWf is not null)
                    return (false, $"Workflow exists with code {existingWf.Code} for plan {planPublicId}");

                var randomPublicId = new RandomPublicId();
                string wkfPublicId = randomPublicId.generate("wkf");

                var newWkf = new Workflow()
                {
                    PublicId = wkfPublicId,
                    PlanId = p.ID,
                    Code = code,
                    Description = description
                };

                _cigDbcontext.Workflow.Add(newWkf);

                await _cigDbcontext.SaveChangesAsync();

                return (true, newWkf.PublicId);
            }
            catch (Exception ex)
            {
                return (false, ex.Message);
            }            
        }
        public async Task<(bool IsCreated, string response)> CreateSubscription(string subscriberEmail, string planPublicId)
        {
            try
            {
                ApplicationUser? aUser = _cigDbcontext.ApplicationUser.Where(u => u.UserName == subscriberEmail).FirstOrDefault();
                if (aUser is null)
                    return (false, "User not found");

                Plan? plan = _cigDbcontext.Plan.Where(u => u.PublicId == planPublicId).FirstOrDefault();
                if (plan is null)
                    return (false, "Plan not found");

                var randomPublicId = new RandomPublicId();
                string subPublicId = randomPublicId.generate("sub");

                DateTime sDate = DateTime.UtcNow;
                DateTime eDate = default;

                if (plan.Code.ToLower() == PlanType.FREE.ToString().ToLower())
                {
                    eDate = sDate.AddDays(365);
                }
                if (plan.Code.ToLower() == PlanType.TRIAL.ToString().ToLower())
                {
                    eDate = sDate.AddDays(30);
                }
                if (plan.Code.ToLower() == PlanType.STANDARD.ToString().ToLower())
                {
                    //No eDate
                }

                var newSub = new Subscription()
                {
                    PublicId = subPublicId,
                    OrganizationID = aUser.OrganizationID,
                    PlanID = plan.ID,
                    StartDate = sDate,
                    EndDate = eDate
                };

                _cigDbcontext.Subscription.Add(newSub);

                await _cigDbcontext.SaveChangesAsync();

                return (true, newSub.PublicId);
            }
            catch (Exception ex)
            {
                return (false, ex.Message);
            }
        }
        public async Task<(bool IsCreated, string publicId, string response)> CreateInventoryLKQSearch(
            string invLinePublicId, InventoryLKQSearch invLkqSearch)
        {
            try
            {
                InventoryLine invLine =
                  _cigDbcontext.InventoryLine.Where(x => x.PublicId == invLinePublicId).FirstOrDefault();

                if (invLine is null)
                    return (false, "", $"Could not find Inventory line: {invLinePublicId}");

                var randomPublicId = new RandomPublicId();
                string publicId = randomPublicId.generate("");

                invLkqSearch.PublicId = publicId;
                invLkqSearch.InventoryLineID = invLine.ID;

                _cigDbcontext.InventoryLKQSearch.Add(invLkqSearch);

                await _cigDbcontext.SaveChangesAsync();

                return (true, publicId, "Success");
            }
            catch (Exception ex)
            {
                return (false, "", ex.Message);
            }
        }
        public async Task<Event> LogTranscriptionEvent(
            string pubPrefix, string evPrefix, int eventTypeId, int publisherId, dynamic data)
        {
            string eventPrefix = "TR";

            string userName = data?.requestorEmailId;

            if (!String.IsNullOrEmpty(pubPrefix))
            {
                if (!String.IsNullOrEmpty(evPrefix))
                {
                    eventPrefix = string.Concat(pubPrefix, "-", evPrefix);
                }
                else
                {
                    eventPrefix = pubPrefix;
                }
            }

            var randomPublicId = new RandomPublicId();
            string evPublicId = randomPublicId.generate(eventPrefix);

            ApplicationUser? au = 
                _cigDbcontext.ApplicationUser
                .Where(u => u.UserName == userName)
                .FirstOrDefault();

            var e = new Event();

            e.PublicId = evPublicId;
            e.EventTypeID = eventTypeId;
            e.PublisherID = publisherId;
            e.OrganizationID = au.OrganizationID;
            e.Payload = JsonConvert.SerializeObject(data);

            e.WorkflowID = -2147483639;

            _cigDbcontext.Event.Add(e);

            await _cigDbcontext.SaveChangesAsync();

            List<EventAdditionalProperties> eapList = new List<EventAdditionalProperties>();

            eapList.Add(new EventAdditionalProperties { EventID = e.ID, PropertyName = "FileName", PropertyValue = data?.fileName });
            
            _cigDbcontext.EventAdditionalProperties.AddRange(eapList);

            await _cigDbcontext.SaveChangesAsync();

            InventoryHeader ih = new InventoryHeader()
            {
                PublicId = randomPublicId.generate(eventPrefix),
                EventID = e.ID,
                Status = "Transcribing Audio",
                SourceName = "File",
                SourceEntityName = data?.fileName,
                OrganizationID = au.OrganizationID
            };

            _cigDbcontext.InventoryHeader.Add(ih);

            await _cigDbcontext.SaveChangesAsync();

            return e;
        }
        public async Task<EventLog> LogEventProcessing(
            int eventId, bool isSuccessful, string error, string outboundPayload)
        {
            var el = new EventLog();

            el.EventID = eventId;
            el.IsSuccessful = isSuccessful;
            el.Error = error;
            el.OutboundPayload = outboundPayload;

            _cigDbcontext.EventLog.Add(el);

            Event e = await _cigDbcontext.Event.Where(e => e.ID == eventId).FirstAsync();

            e.IsProcessed = true;
            e.IsSuccessful = isSuccessful;
            e.CompletedRetries = e.CompletedRetries + 1;
            e.ModifiedOn = DateTime.UtcNow;

            _cigDbcontext.Event.Update(e);

            await _cigDbcontext.SaveChangesAsync();

            return el;
        }
        public async Task<Event> SetEventWorkflow(int eventId, int workflowStep)
        {
            Event e = await _cigDbcontext.Event.Where(e => e.ID == eventId).FirstAsync();

            e.LastWorkflowStep =
                (workflowStep == 1) ?
                    InventoryTranscriptionWorkflowStep.Audio2Text.GetDisplayName() :
                    (workflowStep == 2) ?
                        InventoryTranscriptionWorkflowStep.Text2FormattedLines.GetDisplayName() :
                        (workflowStep == 3) ?
                            InventoryTranscriptionWorkflowStep.FormattedLines2LinesJson.GetDisplayName() :
                            InventoryTranscriptionWorkflowStep.LinesJson2InventoryJson.GetDisplayName();

            e.ModifiedOn = DateTime.UtcNow;

            _cigDbcontext.Event.Update(e);

            await _cigDbcontext.SaveChangesAsync();

            return e;
        }
        public async Task<EventLog> SetEventToError(int eventId, string errorType, string error)
        {
            var el = new EventLog();

            el.EventID = eventId;
            el.Error = error;
            
            _cigDbcontext.EventLog.Add(el);

            Event e = await _cigDbcontext.Event.Where(e => e.ID == eventId).FirstAsync();

            e.IsProcessed = true;
            e.IsSuccessful = false;
            e.ErrorType = errorType;
            e.ModifiedOn = DateTime.UtcNow;

            _cigDbcontext.Event.Update(e);

            await _cigDbcontext.SaveChangesAsync();

            return el;
        }
        public async Task<EventLog> NewEventLog(
            int eventId, bool isSuccessful, string error, string outboundPayload)
        {
            var el = new EventLog();

            el.EventID = eventId;
            el.IsSuccessful = isSuccessful;
            el.Error = error;
            el.OutboundPayload = outboundPayload;

            _cigDbcontext.EventLog.Add(el);

            await _cigDbcontext.SaveChangesAsync();

            return el;
        }
        public async Task<EventLog> NewEventLog(
            string eventPublicId, bool isSuccessful, string error, string outboundPayload)
        {
            Event e = _cigDbcontext.Event.Where(t => t.PublicId == eventPublicId).FirstOrDefault();

            var el = new EventLog();

            el.EventID = e.ID;
            el.IsSuccessful = isSuccessful;
            el.Error = error;
            el.OutboundPayload = outboundPayload;

            _cigDbcontext.EventLog.Add(el);

            await _cigDbcontext.SaveChangesAsync();

            return el;
        }
        public async Task<AIProcessingResult> LogInventoryTranscription(
            int eventId, string textResponse, string textFormatted, string htmlFormatted ,string jsonResponse)
        {
            var te = new AIProcessingResult();

            te.EventId = eventId;
            te.TextResult = textResponse;
            te.FormattedTextResult = textFormatted;
            te.FormattedHtmlResult = htmlFormatted;
            te.JsonResult = jsonResponse;

            _cigDbcontext.AIProcessingResult.Add(te);

            await _cigDbcontext.SaveChangesAsync();

            return te;
        }
        public async Task<ChatGPTMessage> LogChatGPTMessage(
            string chatThreadId, string userId, string role, string message)
        {
            var c = new ChatGPTMessage();

            c.ChatThreadID = chatThreadId;
            c.UserID = userId;
            c.Role = role;
            c.Message= message;

            _cigDbcontext.ChatGPTMessage.Add(c);

            await _cigDbcontext.SaveChangesAsync();

            return c;
        }
        public List<ChatGPTMessage> GetGPTMessages(string chatThreadId)
        {
            List<ChatGPTMessage> chatGPTMessages = 
                _cigDbcontext.ChatGPTMessage
                .Where(m => m.ChatThreadID == chatThreadId)
                .OrderBy(m => m.CreatedOn)
                .ToList();
            
            return chatGPTMessages;
        }
        public async Task<DocumentUpload> LogDocumentUpload(
            string referenceId, IFormFile file, string fileType, string description)
        {
            var d = new DocumentUpload();

            System.IO.FileInfo f = new System.IO.FileInfo(file.FileName);

            string trustedFileNameForFileStorage =
                string.Format("{0}.{1}", Path.GetRandomFileName().Substring(0, 8), f.Extension);

            d.OriginalName = f.Name;
            d.GeneratedName = trustedFileNameForFileStorage;
            d.Category = fileType;
            d.MimeType = file.ContentType;
            d.Description = description;

            _cigDbcontext.DocumentUpload.Add(d);

            await _cigDbcontext.SaveChangesAsync();

            return d;
        }
        public Publisher? GetPublisher(string publisherCode)
        {
            Publisher? p = _cigDbcontext.Publisher.Where(p => p.Code == publisherCode).FirstOrDefault();

            if (p is null)
                return null;

            return p;
        }
        public EventType? GetEventType(string eventCode)
        {
            EventType? et = _cigDbcontext.EventType.Where(et => et.Code == eventCode).FirstOrDefault();

            if (et is null)
                return null;

            return et;
        }
        public string? GetEventPublisher(string eventPublicId)
        {
            var query =
                        (
                        from e in _cigDbcontext.Event
                        where e.PublicId == eventPublicId
                        join p in _cigDbcontext.Publisher
                        on e.PublisherID equals p.ID
                        select new
                        {
                            publisherCode = p.Code
                        }
                        ).FirstOrDefault();

            return query.publisherCode;
        }
        public List<Events> GetEvents(string eventCode)
        {
            List<Events> events = 
                (
                    (
                        from es in _cigDbcontext.Events
                        where es.Event_Name == eventCode
                        select new Events
                        {
                            Event_PublicID = es.Event_PublicID
                            ,Occured_On = es.Occured_On
                            //,Status = (es.IsProcessed? "PROCESSED" : "QUEUED")
                            ,Status = (es.IsProcessed? (es.IsSuccessful? "PROCESSED" : "ERROR") : "QUEUED")
                            ,ProcessedOn = (es.ProcessedOn == null? null : es.ProcessedOn)
                            /*,PolicyNumber = es.PolicyNumber
                            ,ClaimNumber = es.ClaimNumber
                            ,ServiceRequestNumber = es.ServiceRequestNumber
                            ,CarrierName = es.CarrierName
                            ,TPAName = es.TPAName
                            ,InsuredFullName = es.InsuredFullName*/
                            ,FileName = es.FileName
                        }
                    )
                    .OrderByDescending(e => e.Occured_On)
                    .ToList()
                );
            
            return events;
        }
        public List<Events> GetEvents(string eventCode, string userName)
        {
            ApplicationUser? au =
                _cigDbcontext.ApplicationUser
                .Where(u => u.UserName == userName)
                .FirstOrDefault();

            if (au is null)
                return null;

            List<Events> events =
                (
                    (
                        from es in _cigDbcontext.Events
                        where es.Event_Name == eventCode
                        where es.Organization_ID == au.OrganizationID
                        select new Events
                        {
                            Event_PublicID = es.Event_PublicID
                            ,
                            Occured_On = es.Occured_On
                            //,Status = (es.IsProcessed? "PROCESSED" : "QUEUED")
                            ,
                            Status = (es.IsProcessed ? (es.IsSuccessful ? "PROCESSED" : "ERROR") : "QUEUED")
                            ,
                            ProcessedOn = (es.ProcessedOn == null ? null : es.ProcessedOn)
                            /*,PolicyNumber = es.PolicyNumber
                            ,ClaimNumber = es.ClaimNumber
                            ,ServiceRequestNumber = es.ServiceRequestNumber
                            ,CarrierName = es.CarrierName
                            ,TPAName = es.TPAName
                            ,InsuredFullName = es.InsuredFullName*/
                            ,
                            FileName = es.FileName
                        }
                    )
                    .OrderByDescending(e => e.Occured_On)
                    .ToList()
                );

            return events;
        }
        public dynamic GetInventoryHeaders(string userName)
        {
            ApplicationUser? au =
                _cigDbcontext.ApplicationUser
                .Where(u => u.UserName == userName)
                .FirstOrDefault();

            if (au is null)
                return null;

            var invheaders =
                (
                    (
                        from ih in _cigDbcontext.InventoryHeader
                        join e in _cigDbcontext.Event on ih.EventID equals e.ID
                        where ih.OrganizationID == au.OrganizationID
                        select new
                        {

                            ih.PublicId,
                            Status = ih.Status,
                            EventStatus = (e.IsProcessed ? (e.IsSuccessful ? "PROCESSED" : "ERROR") : "QUEUED"),
                            ProcessedOn = e.ModifiedOn,
                            OccuredOn = e.CreatedOn,
                            Source = ih.SourceName,
                            FileName = ih.SourceEntityName
                        }
                    )
                    .OrderByDescending(x => x.OccuredOn)
                    .ToList()
                );

            return invheaders;
        }
        public List<Events> GetPricingEvents()
        {
            List<Events> events = 
                (
                    (
                        from es in _cigDbcontext.Events
                        where es.Event_Name == "content.inventory.pricing"
                        select new Events
                        {
                            Event_PublicID = es.Event_PublicID
                            ,Occured_On = es.Occured_On
                            ,Status = (es.IsProcessed? "PROCESSED" : "QUEUED")
                            ,ProcessedOn = (es.ProcessedOn == null? null : es.ProcessedOn)
                            ,PolicyNumber = es.PolicyNumber
                            ,ClaimNumber = es.ClaimNumber
                            ,ServiceRequestNumber = es.ServiceRequestNumber
                            ,CarrierName = es.CarrierName
                            ,TPAName = es.TPAName
                            ,InsuredFullName = es.InsuredFullName
                            ,PayloadArrayCount = ((JArray)JsonConvert.DeserializeObject(es.Payload)).Count
                        }
                    )
                    .OrderByDescending(e => e.Occured_On)
                    .ToList()
                );
            
            return events;
        }
/*        
        public List<dynamic> GetPricingDetails(string eventPublicId)
        {
            Event e = _cigDbcontext.Event.Where(x => x.PublicId == eventPublicId).FirstOrDefault();

            var results =
                        (
                        from e in _cigDbcontext.Event
                        where e.PublicId == eventPublicId
                        join p in _cigDbcontext.Assess
                        on e.PublisherID equals p.ID
                        select new
                        {
                            publisherCode = p.Code
                        }
                        ).FirstOrDefault();

            return results;
        }
*/
        public List<Events> GetEventDetails(string eventCode)
        {
            List<Events> events =
                (
                    (
                        from es in _cigDbcontext.Events
                        where es.Event_Name == eventCode
                        select new Events
                        {
                            Event_PublicID = es.Event_PublicID,
                            Occured_On = es.Occured_On,
                            Status = (es.IsProcessed ? "PROCESSED" : "QUEUED"),
                            ProcessedOn = (es.ProcessedOn == null ? null : es.ProcessedOn)
                        }
                    )
                    .OrderByDescending(e => e.Occured_On)
                    .ToList()
                );

            return events;
        }
        public List<ViewAIProcessingResult> GetAIProcessingResults(string eventPublicId)
        {
            List<ViewAIProcessingResult> aiResults =
                _cigDbcontext.ViewAIProcessingResult.Where(x => x.EventPublicID == eventPublicId).ToList();
            
            return aiResults;
        }
        public email_attachment GetAttachmentsOfEmail(int eventId)
        {
            email_attachment emailAttachment =                
                    (
                        from em in _cigDbcontext.EmailMessage
                        join ema in _cigDbcontext.EmailMessageAttachment on em.ID equals ema.MESSAGEID
                        where (em.EventId == eventId)
                        select new email_attachment
                        {
                            storageLocation = em.STORAGELOCATION,
                            fileName = ema.ATTACHMENTORIGINALNAME
                        }
                    )
                    .FirstOrDefault();

            return emailAttachment;
        }
        public async Task<ChatCompletionLog> LogChatCompletion(
            string? eventPublicId, string chatType, CSAzOaiChatCompletion chatCompletion)
        {
            var ccLog = new ChatCompletionLog();

            Event e = await _cigDbcontext.Event.Where(e => e.PublicId == eventPublicId).FirstAsync();

            ccLog.EventID = e.ID;
            ccLog.ChatType = chatType;
            ccLog.ChatOptions = chatCompletion.ChatOptions;
            ccLog.SystemChatMessage = chatCompletion.SystemChatMessage;
            ccLog.UserChatMessage = chatCompletion.UserChatMessage;
            ccLog.CompletionId = chatCompletion.CompletionId;
            ccLog.Model = chatCompletion.Model;
            ccLog.ResponseMessage = chatCompletion.ResponseMessage;
            ccLog.Fingerprint = chatCompletion.Fingerprint;
            ccLog.FinishReason = chatCompletion.FinishReason;
            ccLog.PromptTokens = chatCompletion.PromptTokens;
            ccLog.CompletionTokens = chatCompletion.CompletionTokens;
            ccLog.TotalTokens = chatCompletion.TotalTokens;
            ccLog.CreatedOn = chatCompletion.CreatedOn;

            _cigDbcontext.ChatCompletionLog.Add(ccLog);

            await _cigDbcontext.SaveChangesAsync();

            return ccLog;
        }
        public async Task
            <(Boolean IsCreated, string errorMessage)> 
            CreateBulkInventoryLineQuote(List<InventoryLineQuoteDTO> invLineQuoteDTOs)
        {
            try
            {
                foreach (InventoryLineQuoteDTO invLineQuoteDTO in invLineQuoteDTOs)
                {
                    var randomPublicId = new RandomPublicId();
                    string publicId = randomPublicId.generate("");

                    InventoryLineQuote invLineQuote = new InventoryLineQuote()
                    {
                        PublicId = publicId,
                        InventoryLineID = invLineQuoteDTO.inventoryline_id,
                        QuotedItemDescription = invLineQuoteDTO.product_title,
                        QuotedItemCost = invLineQuoteDTO.price,
                        QuotedItemVendor = invLineQuoteDTO.source,
                        QuotedItemURL = invLineQuoteDTO.product_link
                    };
                    _cigDbcontext.InventoryLineQuote.Add(invLineQuote);
                }

                await _cigDbcontext.SaveChangesAsync();

                return (true, "");
            }
            // Ref: https://learn.microsoft.com/en-us/answers/questions/1403250/avoiding-duplicate-inserts-with-entity-framework
            catch (DbUpdateException ex)
            {
                var sqlException = ex.GetBaseException() as SqlException;
                return (false, $"DbUpdateException when creating quotes: {ex.InnerException}");
            }
            catch (Exception ex)
            {
                return (false, $"Exception when creating quotes: {ex.Message}");
            }
        }
        public async Task<(Boolean IsCreated, string quotePublicId, string errorMessage)> NewInventoryLineQuote(
            string invLinePublicId, string description, decimal price, string source, string url)
        {
            try
            {
                InventoryLine invLine = 
                    _cigDbcontext.InventoryLine.Where(x => x.PublicId == invLinePublicId).FirstOrDefault();

                if (invLine is null)
                    return (false, "", $"Could not find Inventory line: {invLinePublicId}");

                var randomPublicId = new RandomPublicId();
                string publicId = randomPublicId.generate("");

                InventoryLineQuote invLineQuote = new InventoryLineQuote()
                {
                    PublicId = publicId,
                    InventoryLineID = invLine.ID,
                    QuotedItemDescription = description,
                    QuotedItemCost = price,
                    QuotedItemVendor = source,
                    QuotedItemURL = url
                };

                _cigDbcontext.InventoryLineQuote.Add(invLineQuote);

                await _cigDbcontext.SaveChangesAsync();

                return (true, invLineQuote.PublicId, "");
            }
            // Ref: https://learn.microsoft.com/en-us/answers/questions/1403250/avoiding-duplicate-inserts-with-entity-framework
            catch (DbUpdateException ex)
            {
                var sqlException = ex.GetBaseException() as SqlException;
                if (sqlException.Number == 2627)
                {
                    return (false, "", $"Inventory line {invLinePublicId} already exists");
                }
                else
                {
                    return (false, "", $"Error {ex.Message} when creating quote for Inventory line: {invLinePublicId}");
                }
            }
            catch (Exception ex)
            {
                return (false, "", $"Error {ex.Message} when creating quote for Inventory line: {invLinePublicId}");
            }
        }
        public async Task<(Boolean IsDeleted, string errorMessage)> DeleteInventoryLineQuote(string invLinePublicId)
        {
            try
            {
                InventoryLine invLine =
                    _cigDbcontext.InventoryLine.Where(x => x.PublicId == invLinePublicId).FirstOrDefault();

                if (invLine is null)
                    return (false, $"Could not find Inventory line: {invLinePublicId}");

                InventoryLineQuote ilq =
                    _cigDbcontext.InventoryLineQuote.Where(x => x.InventoryLineID == invLine.ID).First();

               _cigDbcontext.InventoryLineQuote.Remove(ilq);

                await _cigDbcontext.SaveChangesAsync();

                return (true, $"Delete Inventory line: {invLinePublicId}");
            }
            catch (DbUpdateException ex)
            {
                var sqlException = ex.GetBaseException() as SqlException;
                if (sqlException.Number == 2627)
                {
                    return (false, $"Inventory line {invLinePublicId} already exists");
                }
                else
                {
                    return (false, $"Error {ex.Message} when deleting quote for Inventory line: {invLinePublicId}");
                }
            }
            catch (Exception ex)
            {
                return (false, $"Error {ex.Message} when deleting quote for Inventory line: {invLinePublicId}");
            }
        }
        public dynamic GetInventoryLineQuote(string invLinePublicId)
        {
            var invLineQuote =
            (
                from il in _cigDbcontext.InventoryLine
                join ilq in _cigDbcontext.InventoryLineQuote on il.ID equals ilq.InventoryLineID
                where il.PublicId == invLinePublicId
                select( new
                {
                    ilq.PublicId,
                    ilq.QuotedItemDescription,
                    ilq.QuotedItemBrandManufacturer,
                    ilq.QuotedItemModel,
                    ilq.QuotedItemVendor,
                    ilq.QuotedItemQuantity,
                    ilq.QuotedItemCost,
                    ilq.QuotedItemURL
                })
            );

            return invLineQuote;
            
        }
        public dynamic GetAllQuotedItems(string inventoryPublicId)
        {
            var items =
            (
                from ilq in _cigDbcontext.InventoryLineQuote
                join il in _cigDbcontext.InventoryLine on ilq.InventoryLineID equals il.ID
                join ih in _cigDbcontext.InventoryHeader on il.InventoryHeaderID equals ih.ID
                where ih.PublicId == inventoryPublicId
                select (new
                {
                    inventoryPublicId = il.PublicId,
                    inventoryQuotePublicId = ilq.PublicId,
                    ilq.QuotedItemDescription,
                    ilq.QuotedItemBrandManufacturer,
                    ilq.QuotedItemModel,
                    ilq.QuotedItemVendor,
                    ilq.QuotedItemQuantity,
                    ilq.QuotedItemCost,
                    ilq.QuotedItemURL
                })
            );
            return items;
        }
        public async Task<AdobeSignLog> LogAdobeSignResult(
            string? eventPublicId, string documentType, string memberEmail, AdobeClientReponse acr)
        {
            var asLog = new AdobeSignLog();

            Event e = await _cigDbcontext.Event.Where(e => e.PublicId == eventPublicId).FirstAsync();

            asLog.EventID = e.ID;
            asLog.DocumentType = documentType;
            asLog.MemberEmail = memberEmail;
            asLog.IsSuccessfull = acr.IsSuccessfull;
            asLog.ErrorType = acr.IsSuccessfull ? null : acr.Error.ToString();
            asLog.ErrorDescription = acr.ErrorDescription;
            asLog.UploadDocumentRequest = acr.TransientDocumentsRequest;
            asLog.UploadDocumentResponse = acr.TransientDocumentsResponse;
            asLog.TransientDocumentId = acr.DocumentUploadedId;
            asLog.CreateAgreementRequest = acr.AgreementsRequest;
            asLog.CreateAgreementResponse = acr.AgreementsResponse;
            asLog.UploadDocumentResponse = acr.AgreementsResponse;
            asLog.AgreementId = acr.AgreementSentId;
            asLog.WebhookRequest = acr.WebhooksRequest;
            asLog.WebhookResponse = acr.WebhooksResponse;
            asLog.WebhookId = acr.WebhookId;
            asLog.CreatedOn = DateTime.Now;

            _cigDbcontext.AdobeSignLog.Add(asLog);

            await _cigDbcontext.SaveChangesAsync();

            return asLog;
        }
        public async Task<SubscriberDTO> GetSubscriberOfEvent(string? eventPublicId)
        {
            SubscriberDTO subscriber =
                (
                    from e in _cigDbcontext.Event
                    join et in _cigDbcontext.EventType on e.EventTypeID equals et.ID
                    join s in _cigDbcontext.Subscriber on et.ID equals s.EventTypeId
                    join ap in _cigDbcontext.ApiPath on s.ApiPathId equals ap.ID
                    join a in _cigDbcontext.Api on ap.ApiId equals a.ID
                    where e.PublicId == eventPublicId
                    select new SubscriberDTO
                    {
                        BaseUrl = a.BaseUrl,
                        Path = ap.Path,
                        OperationType = ap.OperationType,
                        Code = s.Code
                    }
                ).FirstOrDefault();

            return subscriber;
        }
        public async Task<PublisherDTO> GetPublisherDTO(string? eventPublicId)
        {
            PublisherDTO publisher =
                (
                    from e in _cigDbcontext.Event
                    join p in _cigDbcontext.Publisher on e.PublisherID equals p.ID
                    join ap in _cigDbcontext.ApiPath on p.NotificationApiPathId equals ap.ID
                    join a in _cigDbcontext.Api on ap.ApiId equals a.ID
                    where e.PublicId == eventPublicId
                    select new PublisherDTO
                    {
                        NotificationEmail = p.NotificationEmail,
                        IsActive = p.IsActive,
                        NotifyOnlyErrors = p.NotifyOnlyErrors,
                        BaseUrl = a.BaseUrl,
                        Path = ap.Path,
                        OperationType = ap.OperationType,
                        Url = string.Concat(a.BaseUrl, ap.Path)
                    }
                ).FirstOrDefault();

            return publisher;
        }
        public string GetPublisherCode(string? eventPublicId)
        {
            var publisher =
                (
                    from e in _cigDbcontext.Event
                    join p in _cigDbcontext.Publisher on e.PublisherID equals p.ID
                    where e.PublicId == eventPublicId
                    select new PublisherDTO
                    {
                        Code = p.Code
                    }
                ).FirstOrDefault();

            return publisher.Code;
        }
        public async Task<SubscriberDTO> GetSubscriberOfEvent(int eventd)
        {
            SubscriberDTO subscriber =
                (
                    from e in _cigDbcontext.Event
                    join et in _cigDbcontext.EventType on e.EventTypeID equals et.ID
                    join s in _cigDbcontext.Subscriber on et.ID equals s.EventTypeId
                    join ap in _cigDbcontext.ApiPath on s.ApiPathId equals ap.ID
                    join a in _cigDbcontext.Api on ap.ApiId equals a.ID
                    where e.ID == eventd
                    select new SubscriberDTO
                    {
                        BaseUrl = a.BaseUrl,
                        Path = ap.Path,
                        OperationType = ap.OperationType,
                        Code = s.Code
                    }
                ).FirstOrDefault();

            return subscriber;
        }
    }
    public class email_attachment
    {
        public string? storageLocation { get; set; }
        public string? fileName { get; set; }
    }
}

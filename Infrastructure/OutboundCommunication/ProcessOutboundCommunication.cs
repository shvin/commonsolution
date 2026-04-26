using Azure.Data.Tables;
using GCS.Common.Models.CIG;
using GCS.Common.Models.ISS;
using Microsoft.Azure.Documents.Client;
using Microsoft.Azure.Documents.Linq;
using Microsoft.Azure.WebJobs;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using SendGrid.Helpers.Mail;
using SendGrid;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory.Database;
using Azure;
using GCS.CIG.Utilities;
using Microsoft.Extensions.Configuration;
using SCS.CC.Models;
using System.Net.Mail;
using Google.Protobuf.Reflection;
using CS.Infrastructure.AzureStorage;

namespace CS.Infrastructure.OutComm
{
    public class ProcessOutboundCommunication
    {
        public static async Task Run(
           [ServiceBusTrigger
                (queueName: "communicationrequest",
                Connection = "ServiceBusConnection")
            ]string notificationRequest,

           [CosmosDB(
                databaseName: "Communication",
                collectionName: "NotificationTemplates",
                ConnectionStringSetting = "CosmosDBConnection")
            ] DocumentClient docClient,

           [ServiceBus(
                    queueOrTopicName: "sbq-cig-outbound-twilio-messages",
                    Connection = "ServiceBusConnection")
            ] IAsyncCollector<TwilioOutboundMessage> outTwilioCollector,

           [ServiceBus(
                queueOrTopicName: "sbq-cig-outbound-sendgrid-emails",
                Connection = "ServiceBusConnection")
            ] IAsyncCollector<SendGridOutboundEmail> outSendGridCollector,

           /*[Table(
                "ISSIntegrationRequest")
            ] TableClient integReqclient,*/

           /*[Table(
                "CIGSendGridLog")
            ] TableClient tblClientSGLog,*/

           ILogger log)
        {
            var config = new ConfigurationBuilder()
                    .SetBasePath(Directory.GetCurrentDirectory())
                    .AddJsonFile("appsettings.json", true, true)
                    .AddEnvironmentVariables()
                    .Build();

            string smsTemplate = "";
            string emailTemplate = "";
            dynamic smsParameters = null;
            dynamic sendGridParameters = null;

            CommunicationRequest notification = JsonConvert.DeserializeObject<CommunicationRequest>(notificationRequest);

            log.LogInformation($"Recieved notification : {notification}");
            log.LogDebug($"Notification details : \n {JsonConvert.SerializeObject(notification)}");

            Dictionary<string, string> dataDictionary =
                    JsonConvert.DeserializeObject<Dictionary<string, string>>(JsonConvert.SerializeObject(notification.content));

            foreach (var kvp in dataDictionary)
            {
                log.LogDebug("Key = {0}, Value = {1}", kvp.Key, kvp.Value);
            }

            string docId = notification.templateID;

            log.LogInformation($"Fetching Notification templates with ID : {docId}");

            var option = new FeedOptions { EnableCrossPartitionQuery = true };
            Uri collectionUri = UriFactory.CreateDocumentCollectionUri("Communication", "NotificationTemplates");
            IDocumentQuery<NotificationTemplate> query = docClient.CreateDocumentQuery<NotificationTemplate>(collectionUri, option)
                .Where(p => p.id == docId)
                .AsDocumentQuery();
            while (query.HasMoreResults)
            {
                foreach (NotificationTemplate notifyTemplate in await query.ExecuteNextAsync())
                {
                    smsTemplate = notifyTemplate.SmsTemplate;
                    emailTemplate = notifyTemplate.SendGridTemplate;
                    smsParameters = notifyTemplate.SmsParameters;
                    sendGridParameters = notifyTemplate.SendGridParameters;
                }
            }

            log.LogDebug($"Fetched smsTemplate: {smsTemplate}");
            log.LogDebug($"Fetched emailTemplate: {emailTemplate}");
            log.LogDebug($"Fetched smsParameters: {smsParameters}");
            log.LogDebug($"Fetched sendGridParameters: {sendGridParameters}");

            if (notification.sendSms)
            {
                TwilioOutboundMessage smsMessage = new TwilioOutboundMessage();
                smsMessage.fromPhoneNumber = Environment.GetEnvironmentVariable("FromPhoneNumber");
                smsMessage.toPhoneNumber = notification.toMobile;
                smsMessage.integrationRequestPartitionKey = notification.originatingSystem;
                smsMessage.integrationRequestRowKey = notification.externalReference;

                // Convert parameters JSON into Dictionary
                Dictionary<string, string> smsParametersDictionary =
                    JsonConvert.DeserializeObject<Dictionary<string, string>>(JsonConvert.SerializeObject(smsParameters));
                /*foreach (var kvp in smsParametersDictionary)
                {
                    log.LogInformation("Key = {0}, Value = {1}", kvp.Key, kvp.Value);
                }*/
                string message = new StringFromTemplate(smsTemplate, smsParametersDictionary, dataDictionary).ToString();
                log.LogDebug($"message : {message}");

                smsMessage.message = message;

                await outTwilioCollector.AddAsync(smsMessage);
            }

            if (notification.sendEmail)
            {
                Dictionary<string, string> emailParametersDictionary =
                        JsonConvert.DeserializeObject<Dictionary<string, string>>(JsonConvert.SerializeObject(sendGridParameters));

                /*foreach (var kvp in emailParametersDictionary)
                {
                    log.LogInformation("Key = {0}, Value = {1}", kvp.Key, kvp.Value);
                }*/

                Dictionary<string, string> parametersDictionary = emailParametersDictionary;


                Dictionary<string, string> _parametersDictionary = new Dictionary<string, string>();
                Dictionary<string, string> _emailParametersDictionary = new Dictionary<string, string>();

                _parametersDictionary = parametersDictionary;

                foreach (var dataKvp in dataDictionary)
                {
                    // If the key exists
                    if (_parametersDictionary.ContainsKey(dataKvp.Key))
                    {
                        // Update it
                        _parametersDictionary[dataKvp.Key] = dataDictionary[dataKvp.Key];
                    }
                }

                // ONLY for contens...Can make this more generic, later...
                string claimNumber = "";
                string claimOrdinal = "";
                string url = "";
                // Make key names as parameters
                foreach (var kvp in _parametersDictionary)
                {
                    /*if (docId == "CONTENTS_ALL_INVENTORYAGING") 
                    {
                        if (kvp.Key == "ClaimNumber")
                            claimNumber = kvp.Value;
                        if (kvp.Key == "ClaimOrdinal")
                            claimOrdinal = kvp.Value;

                        if (kvp.Key == "Url")
                        {
                            url = String.Concat(kvp.Value, claimNumber, "/", claimOrdinal);
                            _parametersDictionary[kvp.Key] = url;
                        }                            
                    }*/
                    _emailParametersDictionary.Add(String.Concat(@"{", kvp.Key, @"}"), kvp.Value);
                }
                /*foreach (var kvp in _emailParametersDictionary)
                {
                    log.LogInformation("Key = {0}, Value = {1}", kvp.Key, kvp.Value);
                }*/

                var apiKey = config["SENDGRID_API_KEY"];
                var client = new SendGridClient(apiKey);


                var msg = new SendGridMessage();


                var dynamicTemplateData = emailParametersDictionary;
                msg.SetTemplateData(dynamicTemplateData);

                var templateId = emailTemplate;
                msg.SetTemplateId(templateId);

                var fromEmailAddress = new SendGrid.Helpers.Mail.EmailAddress(config["FromEmailAddress"]);
                msg.SetFrom(fromEmailAddress);

                var toEmailAddress = new SendGrid.Helpers.Mail.EmailAddress(notification.emailId, notification.emailId);
                msg.AddTo(toEmailAddress);

                List<EmailAddress> ccList = new();
                if (notification.ccEmailId != null)
                {
                    foreach (var ccEmail in notification.ccEmailId)
                    {
                        EmailAddress email = new EmailAddress();
                        email.Email = ccEmail;
                        email.Name = ccEmail;
                        ccList.Add(email);
                    }
                    log.LogInformation($"ccList : {ccList.Count}");
                    msg.AddCcs(ccList);
                }

                List<EmailAddress> bccList = new();
                if (notification.bccEmailId != null)
                {
                    log.LogInformation($"notification.ccEmailId : {notification.bccEmailId}");
                    foreach (var bccEmail in notification.bccEmailId)
                    {
                        EmailAddress email = new EmailAddress();
                        email.Email = bccEmail;
                        email.Name = bccEmail;
                        bccList.Add(email);
                    }
                    log.LogInformation($"bccList : {bccList.Count}");
                    msg.AddBccs(bccList);
                }

                if (notification.attachments != null)
                {
                    List<SendGrid.Helpers.Mail.Attachment> attachments = new();

                    //string AzureFileStorageSAS = config["FileStorageSASURL"];
                    //AzureFileShareClient c = new AzureFileShareClient(AzureFileStorageSAS);

                    AzureFileShareClient _shareClient =
                            new AzureFileShareClient(
                                accountName: config["StorageAccountName"],
                                accountKey: config["StorageAccountKey"],
                                shareName: config["StorageShareName"]);

                    foreach (var attachment in notification.attachments)
                    {
                        //Stream stream = await c.GetFile(attachment.fileFolder, attachment.fileName);
                        
                        Stream stream =
                            await _shareClient.GetFileStream(
                                directoryName: attachment.fileFolder,
                                fileName: attachment.fileName);

                        byte[] bytes = new byte[stream.Length + 10];
                        int numBytesToRead = (int)stream.Length;
                        int numBytesRead = 0;
                        do
                        {
                            // Read may return anything from 0 to 10.
                            int n = stream.Read(bytes, numBytesRead, 10);
                            numBytesRead += n;
                            numBytesToRead -= n;
                        } while (numBytesToRead > 0);
                        stream.Close();

                        var atm = new SendGrid.Helpers.Mail.Attachment();
                        atm.Filename = attachment.fileName;
                        atm.Type = attachment.fileMimeType;
                        atm.Content = System.Convert.ToBase64String(bytes);

                        attachments.Add(atm);
                    }
                    msg.AddAttachments(attachments);
                }

                //var msg = MailHelper.CreateSingleTemplateEmail(fromEmailAddress, toEmailAddress, templateId, dynamicTemplateData);

                log.LogInformation($"\n Trying to send email => \n {msg.Serialize()} \n to => \n {notification.emailId}");

                try
                {
                    // Ref: https://github.com/sendgrid/sendgrid-csharp/blob/main/USE_CASES.md
                    //msg.AddCustomArg(customArgKey: "sourceApplicationName", customArgValue: "InsuredPortal");

                    SendGrid.Response response = await client.SendEmailAsync(msg);

                    if (response == null)
                    {
                        var responseBody = await response.Body.ReadAsStringAsync();
                        log.LogInformation($"responseBody => \n {responseBody}");
                    }

                    if (response.StatusCode == System.Net.HttpStatusCode.Accepted)
                    {
                        log.LogInformation($"Successfully sent email");
                        log.LogInformation($"Logging SendGrid headers : {response.Headers.ToString()}");

                        string sgMessageId = response.Headers.GetValues(name: "X-Message-Id").First();

                        /*IntegrationRequest qEntity =
                            integReqclient.GetEntity<IntegrationRequest>(
                                partitionKey: notification.originatingSystem,
                                rowKey: notification.externalReference);

                        qEntity.SendGridMessageSid = sgMessageId;
                        integReqclient.UpdateEntity(
                            entity: qEntity,
                            ifMatch: qEntity.ETag);*/

                        SendGridDeliveryResponse sgDelResp = new SendGridDeliveryResponse();

                        sgDelResp.PartitionKey = notification.emailId;
                        sgDelResp.RowKey = sgMessageId;
                        sgDelResp.IntegrationRequestId = notification.externalReference;


                        sgDelResp.SentOn = DateTime.UtcNow.ToString();
                        sgDelResp.Accepted = true;
                        sgDelResp.response = response.Headers.ToString();

                        //await tblClientSGLog.AddEntityAsync(entity: sgDelResp);

                        log.LogInformation($"" +
                            $"Created SendGridLog using " +
                            $"Partition key : {sgDelResp.PartitionKey} and " +
                            $"RowKey : {sgDelResp.RowKey}");
                    }
                    else
                    {
                        log.LogInformation($"Issue logging SendGrid response");
                        HttpContent responseContent = response.Body;
                        string jsonContent = responseContent.ReadAsStringAsync().Result;
                        log.LogInformation($"SendGrid response : {response.Headers.ToString()}");
                    }
                }
                catch (Exception ex)
                {
                    log.LogInformation($"Error while sending email : {ex.Message}");
                }
            }
        }
    }

    public class NotificationRequest
    {
        /* Email */
        [JsonProperty("IsEmailRequired")]
        public Boolean sendEmail { get; set; } = false;

        [JsonProperty("ToEmailID")]
        public string? emailId { get; set; }

        /* Sms */
        [JsonProperty("IsSmsRequired")]
        public Boolean sendSms { get; set; } = false;

        [JsonProperty("ToMobile")]
        public string? toMobile { get; set; }

        /* WhatsApp */

        [JsonProperty("IsWhatsAppRequired")]
        public Boolean sendWhatsApp { get; set; } = false;

        [JsonProperty("ToWhatsApp")]
        public string? toWhatsApp { get; set; }

        /* Common */

        [JsonProperty("OriginatingSystem")]
        public string? originatingSystem { get; set; }

        [JsonProperty("ExternalReference")]
        public string? externalReference { get; set; }

        [JsonProperty("TemplateID")]
        public string? templateID { get; set; }

        [JsonProperty("Content")]
        public dynamic? content { get; set; }
    }

    /*public class IntegrationRequest : ITableEntity
    {
        // TODO : Ref : https://code-maze.com/azure-table-storage-aspnetcore/
        public string PartitionKey { get; set; }
        public string RowKey { get; set; }
        public string RequestID { get; set; }
        public DateTime ReceivedOn { get; set; }
        public string TenantID { get; set; }
        public string CustomerId { get; set; }
        public string ClaimId { get; set; }
        public string AssignmentId { get; set; }
        public string TwilioMessageSid { get; set; }
        public string SendGridMessageSid { get; set; }
        public string Content { get; set; }
        public DateTimeOffset? Timestamp { get; set; }
        public ETag ETag { get; set; }
    }*/
}

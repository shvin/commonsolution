using CS.Base.Entities.Common;
using CS.Base.Interfaces.AzureTableStorage;
using CS.Base.Utilities;
using CS.Domain.Enums;
using CS.Infrastructure.AzureTableStorage.Entities;

//using Microsoft.EntityFrameworkCore.Metadata.Internal;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.SaaS.Entities
{
    public class ClientWebhookDeliveryLogEntity : BaseTableEntity
    {
        [IgnoreDataMember]
        public string WebhookId => PartitionKey; // Group by the specific webhook config

        [IgnoreDataMember]
        public string LogId => RowKey;

        public string ClientId { get; set; } = default!;
        public string TenantId { get; set; } = default!;

        public string EventType { get; set; } = default!;

        // The Request
        public string Payload { get; set; } = default!; // The JSON sent to the client

        // The Response
        public int StatusCode { get; set; }            // e.g., 200, 404, 500
        public string? ResponseBody { get; set; }      // What the client's server said back
        public string? ErrorMessage { get; set; }      // Any exception message from your code

        // Performance/Retry Data
        public long DurationMs { get; set; }           // How long the HTTP call took
        public int Attempt { get; set; }               // 1, 2, 3...
        public bool IsSuccess { get; set; }

        public static ClientWebhookDeliveryLogEntity CreateNew(
            ClientWebhookEntity webhook,
            string eventType,
            string payload,
            int statusCode,
            bool isSuccess,
            int attempt = 1)
        {
            var entity = new ClientWebhookDeliveryLogEntity
            {
                TenantId = webhook.TenantId,
                ClientId = webhook.ClientId,
                EventType = eventType,
                Payload = payload,
                StatusCode = statusCode,
                IsSuccess = isSuccess,
                Attempt = attempt,
                CreatedOn = DateTime.UtcNow
            };

            // PK = WebhookId (Standard for debugging a specific integration)
            // RK = ReverseTicks_WDL-Hex
            entity.SetTimelineKeys(webhook.WebhookId, "WDL");

            return entity;
        }
    }
    /* 
    1. Debugging a Failing Endpoint:
    If a client says, "I'm not receiving your webhooks," you go to the WebhookDeliveryLogs table and query PartitionKey == "CWH-123".
    Result: You immediately see a chronological list of every attempt, the status code (e.g., 502 Bad Gateway), 
    and the response body from their server.
    2. Audit Trail for Claims:
    Because the log includes the Payload and EventType, you have a permanent record of exactly what data left your system and when.
     */
}

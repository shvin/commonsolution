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
    public class ClientWebhookEntity : BaseTableEntity
    {
        [IgnoreDataMember]
        public string ClientId => PartitionKey;
        [IgnoreDataMember]
        public string WebhookId => RowKey;

        public string TenantId { get; set; } = default!;

        public string Url { get; set; } = default!;
        public string Description { get; set; } = default!;

        // e.g., "workitem.created", "workitem.completed", or "*" for all
        public string EventType { get; set; } = "*";

        // Used to sign the HMAC SHA256 payload so the client can verify it's from you
        public string? Secret { get; set; }

        public bool IsActive { get; set; } = true;

        public int MaxRetryAttempts { get; set; } = 3;

        public int InitialRetryDelaySeconds { get; set; } = 60;

        public string RetryStrategy { get; set; } = "Exponential";

        // Helpful for async debugging/monitoring
        public DateTime? LastTriggeredOn { get; set; }
        public int TotalFailureCount { get; set; }

        public static ClientWebhookEntity CreateNew(string tenantId, string clientId, string url, string eventType, string? secret = null)
        {
            var entity = new ClientWebhookEntity
            {
                TenantId = tenantId,
                Url = url,
                EventType = eventType,
                Secret = secret ?? Guid.NewGuid().ToString("N"), // Generate a signing secret if not provided
                IsActive = true
            };

            // PK = ClientId (To find all webhooks for a specific client instantly)
            // RK = CWH-HexID
            entity.SetChildKeys(clientId, "CWH");

            return entity;
        }
    }
    /* 
    Design must prioritize the ability of a background worker (like an Azure Function or Queue Trigger) 
    to find the correct endpoint instantly when an event occurs (e.g., a WorkItem is updated).
    In an async flow, worker will have the ClientId and the EventType. Therefore, we group webhooks by ClientId.

    Step 1: The Event Happens (Async Worker)
        An Azure Function or Background Service picks up a message: "WorkItem WRK-123 in Client CLN-789 has been completed."
    Step 2: Instant Lookup
        The worker knows the ClientId (CLN-789). It performs a Partition Query on the ClientWebhooks table:
        // Fetching all webhooks for this client is one fast operation
        var webhooks = _table.Query<ClientWebhookEntity>(w => w.PartitionKey == "CLN-789" && w.IsActive == true);

    Step 3: Filter and Execute
        The worker filters the list for the specific EventType (or *) and sends the POST request 
        to the Url using the Secret to sign the body.

    Key design aspects:
    High Throughput: By using ClientId as the PartitionKey, you can scale to millions of webhooks across 
    the system. No matter how big the table gets, looking up the webhooks for a single client remains a sub-10ms operation.
        
    Security Built-in: The Secret property ensures that when your async worker calls the client's URL, 
    the client can trust the data.
    
    Clean Separation: This follows your "1 Table per Entity" rule. The WorkItems table doesn't need to know anything about webhooks. 
    The Async worker acts as the "glue."
    
    Flexible Scope: If you ever need Tenant-level webhooks (global webhooks for all clients), 
    you can simply create a record in this same table where the PartitionKey is the TenantId instead of the ClientId.
     */
}

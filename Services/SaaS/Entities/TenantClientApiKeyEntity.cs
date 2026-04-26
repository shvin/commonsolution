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
    public class TenantClientApiKeyEntity : BaseTableEntity
    {
        // These properties allow the API to "Contextualize" the request
        public string TenantId { get; set; } = default!;
        public string ClientId { get; set; } = default!;

        // Data Properties
        public string KeyPrefix { get; set; } = default!;
        public string HashedKey { get; set; } = default!; // Never store plain text!
        public string? Note { get; set; } // e.g. "Postman Testing Key"
        public bool IsActive { get; set; } = true;
        public DateTime? LastUsedOn { get; set; }

        public static TenantClientApiKeyEntity CreateNew(string tenantId, string clientId, string keyPrefix, string hashedKey)
        {
            var entity = new TenantClientApiKeyEntity
            {
                TenantId = tenantId,
                ClientId = clientId,
                KeyPrefix = keyPrefix,
                HashedKey = hashedKey,
            };
            // PK = KeyPrefix, RK = IDENTITY
            entity.SetApiKeyKeys(keyPrefix);
            return entity;
        }
    }
    /* 
    Step 1: The Request arrives
        Header: X-API-KEY: cl_live_abc123_xyz789
        
    Step 2: Your Middleware splits the key
        Prefix = "cl_live_abc123"
        Secret = "xyz789"
    
    Step 3: Direct Point Lookup (Lightning Fast)
        Code performs a direct lookup:
        // No table scan. This hits the exact partition immediately.
        var apiKeyEntity = await _table.GetEntityAsync<ClientApiKeyEntity>("cl_live_abc123", "IDENTITY");

    Step 4: Validation
        Check IsActive.
        Verify the Secret against the HashedKey.
        The Magic: Now we have the TenantId and ClientId from the apiKeyEntity properties.
    
    Step 5: Process the WorkItem
        Now call your WorkItem logic:
        var newWork = WorkItemEntity.CreateNew(
            apiKeyEntity.TenantId, 
            apiKeyEntity.ClientId, 
            "API_SYSTEM", // CreatedBy
            "Claim from API", 
            "REF-999"
        );
    
    Key design aspects:
        Fastest Auth: By using the KeyPrefix as the PartitionKey, your API authentication takes ~5-10ms. If you used TenantId as the PK, you would have to ask the client to send their TenantId in a separate header, which makes the API harder to use.
        Security: Even if someone guesses a KeyPrefix, they still don't have the Secret.
        Multi-Key Support: A client can have multiple keys (e.g., "Live Key" and "Test Key") because each will have a unique KeyPrefix.
        1 Table per Entity: This lives in its own ClientApiKeys table, keeping your WorkItems table clean.
     */
}

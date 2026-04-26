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
    public class TenantClientEntity : BaseTableEntity
    {
        [IgnoreDataMember] // Previously this was persisted
        public string TenantId => PartitionKey; // Parent Link

        [IgnoreDataMember]
        public string ClientId => RowKey; // Unique Identity

        // Data Properties
        public string Name { get; set; } = default!;
        public string ClientCode { get; set; } = default!; // e.g., "ACME-CORP"
        public string ClientType { get; set; } = "Carrier"; // Carrier | Enterprise | Internal
        public bool IsDefault { get; set; } = false;
        public string? Region { get; set; }
        public string? Timezone { get; set; }
        public bool IsActive { get; set; } = true;

        public static TenantClientEntity CreateNew(string tenantId, string name, string clientCode)
        {
            var entity = new TenantClientEntity
            {
                Name = name,
                ClientCode = clientCode.ToUpper()
            };
            // Use SetChildKeys because we don't need reverse-ticks for a Client list
            entity.SetChildKeys(tenantId, "CLN");
            return entity;
        }
    }
}

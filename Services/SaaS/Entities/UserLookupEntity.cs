using CS.Infrastructure.AzureTableStorage.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.SaaS.Entities
{
    public class UserLookupEntity : BaseTableEntity
    {
        // PK = ExternalUserId (The 'oid' from Entra)
        // RK = ProviderName (e.g., "EntraID")

        public string InternalTenantId { get; set; } = default!;
        public string InternalUserId { get; set; } = default!;
        public string Email { get; set; } = default!;

        public static UserLookupEntity Create(string externalId, string provider, string tenantId, string userId, string email)
        {
            return new UserLookupEntity
            {
                PartitionKey = externalId,
                RowKey = provider,
                InternalTenantId = tenantId,
                InternalUserId = userId,
                Email = email.ToLower().Trim()
            };
        }
    }
}

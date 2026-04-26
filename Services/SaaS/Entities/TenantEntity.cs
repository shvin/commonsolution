using CS.Base.Entities.Common;
using CS.Base.Enums;
using CS.Base.Utilities;
using CS.Infrastructure.AzureTableStorage.Entities;
using CS.Infrastructure.AzureTableStorage.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Runtime.Serialization;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.SaaS.Entities
{
    public class TenantEntity : BaseTableEntity
    {
        [IgnoreDataMember]
        public string TenantId => RowKey; // For Tenants, the ID is the RowKey
        public string PublicId { get; set; } // Continue for backward compatibility. Remove later.
        public string Name { get; set; } = "Personal";
        public TenantType Type { get; set; } = TenantType.Free;
        public TenantCategory Category { get; set; } = TenantCategory.Standard;
        public string Description { get; set; }
        public string? Domain { get; set; } // e.g., tenantA.com
        public string? AzureAdTenantId { get; set; } // External ID Tenant ID (if required)
        public string? IDMSId { get; set; } // External ID Tenant ID (if required)
        public string? ClientId { get; set; } // OAuth Client ID for S2S Authentication
        public bool IsActive { get; set; } = true;
        public bool IsDemo { get; set; } = true;
        public static TenantEntity CreateNew(string description, string idpTenantId, TenantType tenantType)
        {
            var entity = new TenantEntity
            {
                Description = description,
                AzureAdTenantId = idpTenantId,
                IDMSId = idpTenantId
            };

            entity.SetRootKeys("TNT");

            return entity;
        }
    }
}

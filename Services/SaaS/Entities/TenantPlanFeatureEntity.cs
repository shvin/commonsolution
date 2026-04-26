using CS.Domain.Enums;
using CS.Base.Entities.SaaS.Template;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CS.Base.Entities.Common;
using CS.Infrastructure.AzureTableStorage.Entities;
using CS.Base.Enums;

namespace CS.Services.SaaS.Entities
{
    public class TenantPlanFeatureEntity : BaseTableEntity
    {
        public int TenantPlanId { get; set; }
        public string Code { get; set; }
        public string Description { get; set; }
        public bool IsActive { get; set; } = true;
        public static TenantPlanFeatureEntity CreateNew(string tenantPartionKey, string code, string description, string planRowKey)
        {
            var entity = new TenantPlanFeatureEntity
            {
                Code = code,
                Description = description,
                CreatedBy = "System",
                CreatedOn = DateTime.UtcNow
            };

            entity.SetKeys(tenantPartionKey, planRowKey);

            return entity;
        }
    }
}

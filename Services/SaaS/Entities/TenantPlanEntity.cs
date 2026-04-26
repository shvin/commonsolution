using CS.Base.Enums;
using CS.Base.Entities.SaaS.Template;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CS.Base.Entities.Common;
using CS.Infrastructure.AzureTableStorage.Entities;

namespace CS.Services.SaaS.Entities
{
    public class TenantPlanEntity: BaseTableEntity
    {
        public PlanType Code { get; set; } = PlanType.Free;
        public string Description { get; set; } = default!;
        public bool IsActive { get; set; } = true;
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public int? TemplatePlanId { get; set; }

        public static TenantPlanEntity CreateNew(string tenantPartionKey, string description, PlanType planType)
        {
            var entity = new TenantPlanEntity
            {
                Code = planType,
                Description = description,
                CreatedBy = "System",
                CreatedOn = DateTime.UtcNow
            };

            entity.SetPartitionKey(tenantPartionKey);

            return entity;
        }
    }
}

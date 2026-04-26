using CS.Base.Entities.Common;
using CS.Infrastructure.AzureTableStorage.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.SaaS.Entities
{
    public class TenantBusinessUnitEntity : BaseTableEntity
    {
        public int TenantId { get; set; }
        //public Tenant Tenant { get; set; } = default!;

        public int BusinessUnitId { get; set; }
        //public BusinessUnit BusinessUnit { get; set; } = default!;
    }
}

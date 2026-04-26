using CS.Base.Entities.Common;
using CS.Infrastructure.AzureTableStorage.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.SaaS.Entities
{
    public class BusinessUnit : BaseTableEntity
    {
        public string Name { get; set; } = default!;     // e.g., "Legal"
        public string Code { get; set; } = default!;     // e.g., "LEGAL"
        public string? Description { get; set; }

        //public ICollection<TenantBusinessUnit> TenantBusinessUnits { get; set; } = new List<TenantBusinessUnit>();
    }
}

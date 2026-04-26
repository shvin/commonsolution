using CS.Base.Entities.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Entities.SaaS
{
    public class BusinessUnit : BaseEntity
    {
        public string Name { get; set; } = default!;     // e.g., "Legal"
        public string Code { get; set; } = default!;     // e.g., "LEGAL"
        public string? Description { get; set; }

        public ICollection<TenantBusinessUnit> TenantBusinessUnits { get; set; } = new List<TenantBusinessUnit>();
    }
}

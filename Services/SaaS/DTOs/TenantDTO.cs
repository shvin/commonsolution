using CS.Base.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Domain.Dto.SaaS
{
    public class TenantDTO
    {
        public string Description { get; set; } = "Personal";
        public string? SubDomain { get; set; }
        public TenantType Type { get; set; } = TenantType.Free;
        public bool IsDemo { get; set; } = true;
        public bool IsCarrier { get; set; } = false;
        public TenantUserDTO AdminUser { get; set; }
    }
}

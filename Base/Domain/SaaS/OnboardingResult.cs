using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.SaaS
{
    public class OnboardingResult
    {
        public string TenantId { get; set; }
        public string UserId { get; set; }
        public bool IsNew { get; set; } = true;
        public OnboardingResult(string tenantId, string userId, bool isNew = true)
        {
            TenantId = tenantId;
            UserId = userId;
            IsNew = isNew;
        }
    }
}

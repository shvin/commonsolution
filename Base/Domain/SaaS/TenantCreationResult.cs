using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.SaaS
{
    public record TenantCreationResult(string TenantId, string UserId);
    /* domain-level return model
     * This is a simple record (immutable data carrier) that captures just the essential output 
     * of a tenant-creation operation — no infrastructure details, no heavy entity objects.
     * 
     */
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Entities.Workflow
{
    public interface IWorkflowEntity
    {
        string GetEntityId();         // Unique string ID (e.g. Guid, code, etc.)
        string GetEntityType();       // e.g., "Claim", "PurchaseOrder"
        string GetEntityTitle();      // For display/logging purposes
        Guid GetTenantId();           // Link back to tenant context
    }
}

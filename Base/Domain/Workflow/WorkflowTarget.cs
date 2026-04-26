using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.Workflow
{
    public sealed class WorkflowTarget
    {
        public string EntityType { get; }
        public string EntityPublicId { get; }

        public WorkflowTarget(string entityType, string entityPublicId)
        {
            EntityType = entityType ?? throw new ArgumentNullException(nameof(entityType));
            EntityPublicId = entityPublicId ?? throw new ArgumentNullException(nameof(entityPublicId));
        }
    }
}

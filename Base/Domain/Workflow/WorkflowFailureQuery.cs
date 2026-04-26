using CS.Base.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.Workflow
{
    public class WorkflowFailureQuery
    {
        public string TargetEntityType { get; set; } = default!;
        public string TargetEntityPublicId { get; set; } = default!;
        public FailureStatus? Status { get; set; }
    }
}

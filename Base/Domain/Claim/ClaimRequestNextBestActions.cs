using CS.Base.Entities.Workflow;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.Claim
{
    public class ClaimRequestNextBestActions
    {
        public WorkflowDefinition WfDef { get; set; }
        public List<NextActionTaskDto> existingNextBestActions { get; set; }
    }
}

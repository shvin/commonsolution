using CS.Base.Entities.Workflow;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.Claim
{
    public class ClaimScoreRequest
    {
        public WorkflowDefinition WfDef { get; set; }
        public Dictionary<string, object> MetricSchemas { get; set; }
    }
}

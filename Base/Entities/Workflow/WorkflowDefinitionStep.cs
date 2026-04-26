using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Entities.Workflow
{
    public class WorkflowDefinitionStep
    {
        public string Name { get; set; }
        public string Description { get; set; } = default!;
        public string Command { get; set; }
        //public dynamic Inputs { get; set; }
        public Dictionary<string, string>? Inputs { get; set; }
    }
}

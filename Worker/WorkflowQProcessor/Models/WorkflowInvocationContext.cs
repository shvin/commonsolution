using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Worker.WorkflowQProcessor.Models
{
    public class WorkflowInvocationContext
    {
        public string InvocationId { get; init; }
        public string FunctionName { get; init; }
    }
}

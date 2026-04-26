using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.Workflow
{
    public record CreateWorkflowExecutionResult(
    string RowKey,
    string PublicId,
    List<WorkflowStep> Steps);
}

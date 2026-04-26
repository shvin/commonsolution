using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Enums
{
    public enum WorkflowExecutionOutcome
    {
        [Description("Awaiting Processing")]
        NotStarted = 1,
        [Description("Being Processed")]
        InProgress = 2,
        [Description("Successfully Processed")]
        Succeeded = 3,
        [Description("Processing Failed")]
        Failed = 4,
        [Description("Partially Processed")]
        PartiallyCompleted = 5,
        [Description("PreProcessing Failure")]
        DispatchFailed = 10
    }
}

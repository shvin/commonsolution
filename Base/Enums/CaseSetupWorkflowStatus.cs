using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Enums
{
    public enum CaseSetupWorkflowStatus
    {
        [Description("NA")]
        NotApplicable = 1,      // default. Case setup manually
        
        [Description("Awaiting Setup")]
        Queued = 2,
        
        [Description("Setup InProgress")]
        InProgress = 3,     // workflow running
        
        [Description("Setup Complete")]
        Success = 4,         // setup completed
        
        [Description("Setup Failed")]
        Failed = 5,         // blocking failure
        
        [Description("Partially Setup")]
        NeedsReview = 6,     // partial success
        
        [Description("Failed to instantiate setup")]
        InstantiationFailed = 7     // partial success
    }
}

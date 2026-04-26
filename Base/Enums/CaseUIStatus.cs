using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Enums
{
    public enum CaseUIStatus
    {
        [Description("Setup Queued")] // Setup Workflow queued but not started
        SetupQueued = 1,
        
        [Description("Setup InProgress")] // Setup Workflow running
        SetupInProgress = 2,
        
        [Description("Partially Setup")] // Setup Workflow Partial success / human action required
        SetupNeedsReview = 3,
        
        [Description("Setup Failed")] // Setup Workflow failed
        SetupFailed = 4,
        
        [Description("Setup Successfull")] // Setup Workflow successfull, Fully usable case (manual or AI)
        Active =5,
        
        [Description("Paused")] // Temporarily paused
        OnHold = 6,
        
        [Description("Disposed")] // Final decision rendered
        Disposed = 7,
        
        [Description("Closed")] // No further action needed
        Closed = 8,
        
        [Description("Archived")] // Read-only, historical
        Archived = 9
    }

}

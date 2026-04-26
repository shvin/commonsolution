using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Enums
{
    public enum CaseLifecycleStatus
    {
        [Description("Being setup")]
        Draft = 1,                  // Created but not ready
        [Description("Active")]
        Active = 2,                 // Live case
        [Description("Paused")]
        OnHold = 3,                 // Temporarily paused
        [Description("Disposed")]
        Disposed = 4,               // Final decision rendered
        [Description("Closed")]
        Closed = 5,                 // No further action needed
        [Description("Archived")]
        Archived = 6,
        [Description("Setup Incomplete")] // Actual case details not setup, but document indexed. So, only Querying.
        SetupPartial = 7,
        [Description("Setup Failed")] // Setup Workflow failed
        SetupFailed = 8,
    }
}

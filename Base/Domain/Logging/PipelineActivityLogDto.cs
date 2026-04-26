using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.Logging
{
    public class PipelineActivityLogDto
    {
        public string PublicId { get; set; } = default!;
        public string WorkflowExecutionPublicId { get; set; } = default!;
        public string StepName { get; set; } = default!;
        public string Status { get; set; } = default!;            // Success / Failed / Info / Started
        public string Message { get; set; } = default!;           // Short message

        public DateTime Timestamp { get; set; }                   // For sorting in UI
        public string TenantId { get; set; } = default!;
        public string EntityPublicId { get; set; } = default!;       // ClaimId / DocumentId

        public Dictionary<string, object>? Data { get; set; }     // Parsed JSON (optional)
        public string? RawData { get; set; }                      // Raw JSON string for details popup
    }
}

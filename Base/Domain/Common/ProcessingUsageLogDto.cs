using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.Common
{
    public sealed class ProcessingUsageLogDto
    {
        // ---- Who / what / where ----
        public string TenantId { get; set; } = default!;
        public string AppName { get; set; } = default!;
        public string EntityPublicId { get; set; } = default!;     // ClaimId / CaseId
        public string ExecutionId { get; set; } = default!;
        public string CommandName { get; set; } = default!;

        // ---- Provider info ----
        public string Provider { get; set; } = default!;
        public string Operation { get; set; } = default!;
        public string ModelOrService { get; set; } = default!;

        // ---- Usage ----
        public int InputUnits { get; set; }
        public int CachedUnits { get; set; }
        public int OutputUnits { get; set; }
        public double InputUnitsCostUsd { get; set; }
        public double CachedUnitsCostUsd { get; set; }
        public double OutputUnitsCostUsd { get; set; }

        // ---- OPTIONAL payloads ----
        public string? RequestPayloadJson { get; init; } = null;
        public string? ResponsePayloadJson { get; init; } = null;

        public string? CorrelationId { get; set; }
    }
}

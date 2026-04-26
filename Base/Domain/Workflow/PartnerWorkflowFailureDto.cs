using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.Workflow
{
    public class PartnerWorkflowFailureDto
    {
        public string FailureId { get; set; } = default!;
        public string PartnerReference { get; set; } = default!;
        public string WorkflowExecutionPublicId { get; set; } = default!;
        public string Step { get; set; } = default!;
        public string FailureCode { get; set; } = default!;
        public string Message { get; set; } = default!;
        public DateTime OccurredAt { get; set; }
    }
}

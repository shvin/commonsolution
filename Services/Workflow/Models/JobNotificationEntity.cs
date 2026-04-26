using CS.Infrastructure.AzureTableStorage.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.Workflow.Models
{
    public class JobNotificationEntity: BaseTableEntity
    {
        public string UserId { get; set; }

        //public NotificationType Type { get; set; }
        // Info | Progress | Success | Warning | Error

        public string Title { get; set; }
        public string Message { get; set; }

        public string Source { get; set; }
        // "DocumentProcessing", "CaseSetup", "Indexing"

        public string CorrelationId { get; set; }
        // WorkflowExecutionId / JobId

        public int? ProgressPercent { get; set; }

        public bool IsDismissed { get; set; }
        public bool IsActionRequired { get; set; }
    }
}

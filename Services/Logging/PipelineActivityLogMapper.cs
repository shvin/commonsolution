using CS.Base.Domain.Logging;
using CS.Services.Logging.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace CS.Services.Logging
{
    public static class PipelineActivityLogMapper
    {
        public static PipelineActivityLogDto ToDto(this PipelineActivityEntity e)
        {
            Dictionary<string, object>? parsed = null;

            if (!string.IsNullOrWhiteSpace(e.Data))
            {
                try
                {
                    parsed = JsonSerializer.Deserialize<Dictionary<string, object>>(e.Data);
                }
                catch
                {
                    // swallow — keep RawData only
                }
            }

            return new PipelineActivityLogDto
            {
                PublicId = e.PublicId,
                WorkflowExecutionPublicId = e.WorkflowExecutionPublicId,
                StepName = e.StepName,
                Status = e.Status,
                Message = e.Message,
                Timestamp = e.CreatedOn,
                TenantId = e.PartitionKey,
                EntityPublicId = e.EntityPublicId,
                Data = parsed,
                RawData = e.Data
            };
        }
    }
}

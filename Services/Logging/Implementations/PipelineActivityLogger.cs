using Azure.Data.Tables;
using CS.Base.Interfaces.Logging;
using CS.Infrastructure.AzureTableStorage.Interfaces;
using CS.Services.Logging.Models;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography.Xml;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace CS.Services.Logging.Implementations
{
    public class PipelineActivityLogger : IPipelineActivityLogger
    {
        private readonly IEntityService<PipelineActivityEntity> _pipelineActivityEntity;
        private readonly ILogger<PipelineActivityLogger> _logger;
        public PipelineActivityLogger(IEntityService<PipelineActivityEntity> pipelineActivityEntity)
        {
            _pipelineActivityEntity = pipelineActivityEntity;
        }
        public async Task LogAsync(string tenantId, string entityPublicId, string workflowExecutionPublicId, string stepName, string status, string message, object? data = null)
        {
            var json = data != null
            ? JsonSerializer.Serialize(data)
            : "{}";

            var entity = PipelineActivityEntity.CreateNew(tenantId);
            entity.WorkflowExecutionPublicId = workflowExecutionPublicId;
            entity.StepName = stepName;
            entity.Status = status;
            entity.Message = message;
            entity.EntityPublicId = entityPublicId;
            entity.Data = json;

            await _pipelineActivityEntity.UpsertAsync(entity);
        }
    }
}

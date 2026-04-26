using CS.Base.Domain.Common;
using CS.Base.Domain.OpenAI;
using CS.Base.Interfaces.Common;
using CS.Base.Interfaces.OpenAI;
using CS.Base.Interfaces.Storage;
using CS.Infrastructure.AzureTableStorage.Interfaces;
using CS.Infrastructure.Common.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Infrastructure.Common.Services
{
    public class ProcessingUsageTracker : IProcessingUsageTracker
    {
        private readonly IStorageService _blobStorageService;
        private readonly IEntityService<ProcessingUsageLogEntity> _processingUsageLogEntityService;

        public ProcessingUsageTracker(
            IOpenAICostCalculator costCalculator
            , IStorageService blobStorageService
            , IEntityService<ProcessingUsageLogEntity> processingUsageLogEntityService)
        {
            _blobStorageService = blobStorageService;
            _processingUsageLogEntityService = processingUsageLogEntityService;
        }

        public async Task TrackAsync(ProcessingUsageLogDto dto)
        {
            var basePath = $"{dto.TenantId}/openai-logs/{dto.EntityPublicId}/{dto.ExecutionId}";

            string? requestBlobUri = null;
            string? responseBlobUri = null;

            if (!string.IsNullOrWhiteSpace(dto.RequestPayloadJson))
            {
                using var ms = new MemoryStream(Encoding.UTF8.GetBytes(dto.RequestPayloadJson));
                await _blobStorageService.UploadFileAsync(basePath, $"{dto.ExecutionId}.Request.json", ms);
                requestBlobUri = $"{basePath}/{dto.ExecutionId}.Request.json";
            }

            if (!string.IsNullOrWhiteSpace(dto.ResponsePayloadJson))
            {
                using var ms = new MemoryStream(Encoding.UTF8.GetBytes(dto.ResponsePayloadJson));
                await _blobStorageService.UploadFileAsync(basePath, $"{dto.ExecutionId}.Response.json", ms);
                responseBlobUri = $"{basePath}/{dto.ExecutionId}.Response.json";
            }

            ProcessingUsageLogEntity usageLogEntity = 
                ProcessingUsageLogEntity.CreateNew(dto.TenantId, dto.EntityPublicId);

            usageLogEntity.AppName = dto.AppName;
            usageLogEntity.EntityPublicId = dto.EntityPublicId;
            usageLogEntity.ExecutionId = dto.ExecutionId;
            usageLogEntity.CommandName = dto.CommandName;

            usageLogEntity.Provider = dto.Provider;
            usageLogEntity.Operation = dto.Operation;
            usageLogEntity.ModelOrService = dto.ModelOrService;

            usageLogEntity.InputUnits = dto.InputUnits;
            usageLogEntity.OutputUnits = dto.OutputUnits;
            usageLogEntity.CachedUnits = dto.CachedUnits;

            usageLogEntity.InputUnitsCostUsd = dto.InputUnitsCostUsd;
            usageLogEntity.CachedUnitsCostUsd = dto.CachedUnitsCostUsd;
            usageLogEntity.OutputUnitsCostUsd = dto.OutputUnitsCostUsd;

            usageLogEntity.RequestBlobUri = requestBlobUri;
            usageLogEntity.ResponseBlobUri = responseBlobUri;

            await _processingUsageLogEntityService.UpsertAsync(usageLogEntity);
        }
    }
}

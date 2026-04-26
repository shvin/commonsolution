using CS.Infra.OpenAI.Models;
using CS.Infrastructure.AzureTableStorage.Entities;
using CS.Infrastructure.AzureTableStorage.Interfaces;
using CS.Infrastructure.AzureTableStorage.Helpers;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CS.Base.Domain.Case;
using System.Text.Json;
using CS.Services.DocumentExtraction.Entities;
using Microsoft.Graph.Models;
using CS.Base.Interfaces.DocumentExtraction;

namespace CS.Services.DocumentExtraction.Services
{
    public class DocumentExtractionLoggerService : IDocumentExtractionLoggerService
    {
        private readonly IEntityService<DocumentProcessingEntity> _documentProcessingEntity;
        private readonly IEntityService<DocumentProcessingBatchEntity> _documentProcessingBatchEntity;
        private readonly ILogger<DocumentExtractionLoggerService> _logger;
        public DocumentExtractionLoggerService(
            IEntityService<DocumentProcessingEntity> documentProcessingEntity,
            IEntityService<DocumentProcessingBatchEntity> documentProcessingBatchEntity,
            ILogger<DocumentExtractionLoggerService> logger)
        {
            _documentProcessingEntity = documentProcessingEntity;
            _documentProcessingBatchEntity = documentProcessingBatchEntity;
            _logger = logger;
        }
        public async Task<string> LogParentStartAsync(string tenantId, string fileBlobPath, string fileName, int totalPages, int totalBatches)
        {
            var newDocument = DocumentProcessingEntity.CreateNew(tenantId, "");
            newDocument.FileName = fileName;
            newDocument.FileBlobUrlUrl = fileBlobPath;
            newDocument.TotalBatches = totalBatches;
            newDocument.TotalPages = totalPages;

            await _documentProcessingEntity.UpsertAsync(newDocument);

            _logger.LogInformation($"✔ New case {newDocument.PublicId} created for tenant {tenantId}");

            return newDocument.PublicId;
        }
        public async Task<string> LogParentProgressAsync(string tenantId, string documentPublicId, int completedBatches, int failedBatches, string status)
        {
            var allDocs = await _documentProcessingEntity.GetAllAsync(tenantId);
            var specificDoc = allDocs.Where(cd => cd.PartitionKey == tenantId && cd.PublicId == documentPublicId).FirstOrDefault();

            specificDoc.CompletedBatches = completedBatches;
            specificDoc.FailedBatches = failedBatches;
            specificDoc.Status  = status;


            await _documentProcessingEntity.UpsertAsync(specificDoc);

            return specificDoc.PublicId;
        }
        public async Task<string> LogParentCompletionAsync(string tenantId, string documentPublicId, string? finalMergedBlobUrl)
        {
            var allDocs = await _documentProcessingEntity.GetAllAsync(tenantId);
            var specificDoc = allDocs.Where(cd => cd.PartitionKey == tenantId && cd.PublicId == documentPublicId).FirstOrDefault();

            specificDoc.FinalMergedBlobUrl = finalMergedBlobUrl;
            specificDoc.Status = "Completed";

            await _documentProcessingEntity.UpsertAsync(specificDoc);

            return specificDoc.PublicId;
        }
        public async Task<string> LogBatchStartAsync(string tenantId, string documentPublicId, string fileName, string modelId, int batchIndex, int pageStart, int pageEnd, int pageCount, string operationId)
        {
            var newDocBatch = DocumentProcessingBatchEntity.CreateNew(tenantId, "");
            newDocBatch.DocumentProcessingId = documentPublicId;
            newDocBatch.FileName = fileName;
            newDocBatch.ModelId = modelId;
            newDocBatch.BatchIndex = batchIndex;
            newDocBatch.PageStart = pageStart;
            newDocBatch.PageEnd = pageEnd;
            newDocBatch.OperationId = operationId;

            await _documentProcessingBatchEntity.UpsertAsync(newDocBatch);

            _logger.LogInformation($"✔ New case {newDocBatch.PublicId} created for tenant {tenantId}");

            return newDocBatch.PublicId;
        }
        public async Task<string> LogBatchProgressAsync(string tenantId, string documentBatchPublicId, double? percent, string status)
        {
            var allDocBatches = await _documentProcessingBatchEntity.GetAllAsync(tenantId);
            var specificDocBatch = allDocBatches.Where(cd => cd.PartitionKey == tenantId && cd.PublicId == documentBatchPublicId).FirstOrDefault();

            specificDocBatch.PercentComplete = percent;
            specificDocBatch.Status = status;

            await _documentProcessingBatchEntity.UpsertAsync(specificDocBatch);

            return specificDocBatch.PublicId;
        }
        public async Task<string> LogBatchCompletionAsync(string tenantId, string documentBatchPublicId, int pageCount, long durationMs, string responseBlobUrl, string? requestBlobUrl)
        {
            var allDocBatches = await _documentProcessingBatchEntity.GetAllAsync(tenantId);
            var specificDocBatch = allDocBatches.Where(cd => cd.PartitionKey == tenantId && cd.PublicId == documentBatchPublicId).FirstOrDefault();

            specificDocBatch.PageCount = pageCount;
            specificDocBatch.DurationMs = durationMs;
            specificDocBatch.Status = "Completed";
            specificDocBatch.ResponsePayloadBlobUrl = responseBlobUrl;
            specificDocBatch.RequestPayloadBlobUrl = requestBlobUrl;

            await _documentProcessingBatchEntity.UpsertAsync(specificDocBatch);

            return specificDocBatch.PublicId;
        }
        public async Task<string> LogBatchErrorAsync(string tenantId, string documentBatchPublicId, Exception ex)
        {
            var allDocBatches = await _documentProcessingBatchEntity.GetAllAsync(tenantId);
            var specificDocBatch = allDocBatches.Where(cd => cd.PartitionKey == tenantId && cd.PublicId == documentBatchPublicId).FirstOrDefault();

            specificDocBatch.ErrorMessage = $"{ex.Message}. Details: {ex.StackTrace}";
            specificDocBatch.Status = "Error";

            await _documentProcessingBatchEntity.UpsertAsync(specificDocBatch);

            return specificDocBatch.PublicId;
        }        
    }
}

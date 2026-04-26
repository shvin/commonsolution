using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Interfaces.DocumentExtraction
{
    public interface IDocumentExtractionLoggerService
    {
        // ----------------------------
        // 1. PARENT DOCUMENT LOGGING
        // ----------------------------

        Task<string> LogParentStartAsync(
            string tenantId, 
            string fileBlobPath,
            string fileName,
            int totalPages,
            int totalBatches);

        Task<string> LogParentProgressAsync(
            string tenantId, string documentPublicId,
            int completedBatches,
            int failedBatches,
            string status);

        Task<string> LogParentCompletionAsync(
            string tenantId, string documentPublicId,
            string? finalMergedBlobUrl = null);

        // ----------------------------
        // 2. BATCH-LEVEL LOGGING
        // ----------------------------

        Task<string> LogBatchStartAsync(
            string tenantId, string documentPublicId,
            string fileName,
            string modelId,
            int batchIndex,
            int pageStart,
            int pageEnd,
            int pageCount,
            string operationId);

        Task<string> LogBatchProgressAsync(
            string tenantId, string documentBatchPublicId,
            double? percent,
            string status);

        Task<string> LogBatchCompletionAsync(
            string tenantId, string documentBatchPublicId,
            int pageCount,
            long durationMs,
            string responseBlobUrl,
            string? requestBlobUrl = null);

        Task<string> LogBatchErrorAsync(
            string tenantId, string documentBatchPublicId, 
            Exception ex);
    }

}

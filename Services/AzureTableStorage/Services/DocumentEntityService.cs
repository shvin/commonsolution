using CS.Base.Domain.DocumentPreProcessing;
using CS.Base.Interfaces.AzureTableStorage;
using CS.Infrastructure.AzureTableStorage.Interfaces;
using CS.Services.AzureTableStorage.Entities;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.AzureTableStorage.Services
{
    public class DocumentEntityService: IDocumentEntityService
    {
        private readonly ILogger<DocumentEntityService> _logger;
        private readonly IEntityService<DocumentBatchEntity> _documentBatchService;
        public DocumentEntityService(IEntityService<DocumentBatchEntity> documentBatchService, ILogger<DocumentEntityService> logger)
        {
            _logger = logger;
            _documentBatchService = documentBatchService;
        }
        public async Task<string> SaveDocumentBatchesAsync(string saaSTenantId, string documentPublicId, string uploadedBy, List<DocumentBatch> documentBatches)
        {
            foreach (DocumentBatch documentBatch in documentBatches)
            {
                var newCaseDocumentBatch = DocumentBatchEntity.CreateNew(saaSTenantId, documentPublicId, uploadedBy);
                newCaseDocumentBatch.FileName = documentBatch.FileName;
                newCaseDocumentBatch.FileUrl = documentBatch.FileUrl;
                newCaseDocumentBatch.StartPage = documentBatch.StartPage;
                newCaseDocumentBatch.EndPage = documentBatch.EndPage;
                newCaseDocumentBatch.IsFirstPagesExcerpt = documentBatch.IsFirstPagesExcerpt;
                newCaseDocumentBatch.IsLastPagesExcerpt = documentBatch.IsLastPagesExcerpt;

                await _documentBatchService.UpsertAsync(newCaseDocumentBatch);
            }

            return "";
        }
    }
}

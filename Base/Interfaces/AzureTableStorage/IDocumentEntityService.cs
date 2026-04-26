using CS.Base.Domain.DocumentPreProcessing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Interfaces.AzureTableStorage
{
    public interface IDocumentEntityService
    {
        Task<string> SaveDocumentBatchesAsync(string saaSTenantId, string documentPublicId, string uploadedBy, List<DocumentBatch> documentBatches);
    }
}

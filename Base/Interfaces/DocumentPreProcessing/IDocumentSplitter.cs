using CS.Base.Domain.DocumentPreProcessing;
using CS.Base.Domain.Workflow;
using CS.Base.Enums;
using Microsoft.Graph.Models.IdentityGovernance;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Interfaces.DocumentPreProcessing
{
    public interface IDocumentSplitter
    {
        /// <summary>
        /// Splits a document into batches/pages depending on its type.
        /// Handles PDF, Word, TIFF, etc.
        /// Returns a list of SplitBatch (metadata about each split file).
        /// </summary>
        Task<IReadOnlyList<DocumentBatch>> SplitAsync(
            string documentPublicId,
            string saaSTenantId,
            byte[] fileBytes,
            DocumentType documentType,
            string originalFileName,
            string originalFilePath,
            int batchSize,
            string stepName,
            WorkflowContext context);
    }
}

using CS.Base.Domain.DocumentPreProcessing;
using CS.Base.Domain.Workflow;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Interfaces.DocumentPreProcessing
{
    public interface IPdfSplitter
    {
        /// <summary>
        /// Splits a PDF into multiple batch PDF files.
        /// Each output file gets uploaded to the given container/folder.
        /// </summary>
        Task<IReadOnlyList<DocumentBatch>> SplitPdfAsync(
            string documentPublicId,
            string saaSTenantId,
            byte[] fileBytes,
            string originalFileName,
            string filePath,
            int batchSize,
            string stepName,
            WorkflowContext context);
    }
}

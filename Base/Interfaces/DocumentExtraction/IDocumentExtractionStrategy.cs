using CS.Base.Domain.DocumentExtraction;
using CS.Base.Domain.DocumentPreProcessing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Interfaces.DocumentExtraction
{
    public interface IDocumentExtractionStrategy
    {
        Task<DocumentExtractionResult> ExtractAsync(DocumentMetadata meta, IReadOnlyList<DocumentBatch> splitFiles, DocumentBatch file, int startPage);
    }
}

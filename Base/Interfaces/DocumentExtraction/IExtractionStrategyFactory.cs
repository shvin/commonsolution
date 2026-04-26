using CS.Base.Domain.DocumentExtraction;
using CS.Base.Domain.DocumentPreProcessing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Interfaces.DocumentExtraction
{
    public interface IExtractionStrategyFactory
    {
        Task<IDocumentExtractionStrategy> ResolveAsync(DocumentMetadata metadata, IReadOnlyList<DocumentBatch> splitFiles);
    }
}

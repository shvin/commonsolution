using CS.Base.Domain.DocumentPreProcessing;
using CS.Base.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Interfaces.DocumentPreProcessing
{
    public interface IDocumentPreProcessor
    {
        bool CanHandle(DocumentType type);
        Task<IReadOnlyList<DocumentBatch>> ProcessAsync(DocumentPreProcessingRequest request);
    }
}

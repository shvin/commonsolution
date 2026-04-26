using CS.Base.Domain.ClassificationAI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.ClassificationAI.Interfaces
{
    public interface IDocumentClassifierService
    {
        Task<DocumentClassificationResult> ClassifyDocumentAsync(string documentText);
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CS.Base.Domain.DocumentAI.Models;

namespace CS.Base.Domain.DocumentAI.Interfaces
{
    public interface IDocumentExtractionService
    {
        //Task<DocumentExtractionResult> ExtractTextAsync(Stream fileStream, string fileName, string sessionId, CancellationToken cancellationToken = default);
        Task<DocumentExtractionResult> ExtractTextFromBlobAsync(string path, string fileName, CancellationToken cancellationToken = default);
    }
}

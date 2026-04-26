using CS.Base.Domain.DocumentIndexing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Interfaces.DocumentIndexing
{
    public interface IIndexingStrategy
    {
        Task<IndexResult> IndexAsync(IndexDocumentRequest request, CancellationToken cancellationToken = default);
    }
}

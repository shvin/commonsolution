using CS.Infra.VectorEmbedding.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Infra.VectorEmbedding.Interfaces
{
    public interface IVectorEmbeddingService
    {
        Task UpsertAsync(IEnumerable<VectorRecord> vectors, string @namespace);
        Task<IEnumerable<VectorSearchResult>> QueryAsync(float[] embedding, int topK, string? @namespace = null);
    }
}

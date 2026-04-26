using CS.Base.Domain.DocumentIndexing;
using CS.Base.Interfaces.DocumentIndexing;
using CS.Services.DocumentIndexing.Strategy;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.DocumentIndexing.Factory
{
    public class IndexingStrategyFactory
    {
        private readonly IServiceProvider _provider;

        public IndexingStrategyFactory(IServiceProvider provider)
        {
            _provider = provider;
        }

        public IIndexingStrategy Resolve(IndexDocumentRequest request)
        {
            return request.Provider.ToLower() switch
            {
                "pinecone" => _provider.GetRequiredService<PineconeIndexingStrategy>(),
                //"azure" => _provider.GetRequiredService<AzureSearchIndexingStrategy>(),
                //"azure-search" => _provider.GetRequiredService<AzureSearchIndexingStrategy>(),

                _ => throw new InvalidOperationException(
                       $"Unsupported indexing provider: {request.Provider}")
            };
        }
    }
}

using CS.Base.Domain.DocumentAI.Interfaces;
using CS.Base.Interfaces.DocumentAnalysis;
using CS.Infra.AzureAI.DocumentExtraction;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.DocumentAI.Factory
{
    public class DocumentExtractionStrategyFactory : IDocumentExtractionStrategyFactory
    {
        private readonly IServiceProvider _provider;

        public DocumentExtractionStrategyFactory(IServiceProvider provider)
        {
            _provider = provider;
        }

        public IDocumentExtractionService GetService(string provider)
        {
            return provider.ToLower() switch
            {
                "azure" => _provider.GetRequiredService<AzureDocumentExtraction>(),
                /*"aws" => _provider.GetRequiredService<AwsDocumentExtractionService>(),*/
                _ => throw new InvalidOperationException("Unsupported provider")
            };
        }
    }
}

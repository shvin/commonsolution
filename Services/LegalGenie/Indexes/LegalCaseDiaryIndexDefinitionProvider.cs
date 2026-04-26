using Azure.Search.Documents.Indexes;
using Azure.Search.Documents.Indexes.Models;
using CS.Base.Settings;
using CS.Infra.AzureAISearch.Interfaces;
using CS.Infra.AzureAISearch.Models;
using CS.Infrastructure.Http.Interfaces;
using CS.Services.LegalGenie.Payloads;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Infra.AzureAISearch.Indexes
{
    public class LegalCaseDiaryIndexDefinitionProvider : IAzureSearchIndexDefinitionProvider
    {
        private readonly SearchIndexPayload _payload;

        public LegalCaseDiaryIndexDefinitionProvider(SearchIndexPayload payload)
        {
            _payload = payload;
        }

        public string IndexName => _payload.Name;

        public SearchIndexPayload GetIndexPayload() => _payload;
    }
}

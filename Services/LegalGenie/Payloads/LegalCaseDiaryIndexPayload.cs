using Azure.Search.Documents.Indexes.Models;
using CS.Infra.AzureAISearch.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using VectorSearchProfile = CS.Infra.AzureAISearch.Models.VectorSearchProfile;

namespace CS.Services.LegalGenie.Payloads
{
    public class LegalCaseDiaryIndexPayload
    {
        public string Name { get; set; } = "legalcasediary-index";

        public List<SearchFieldV2> Fields { get; set; } = new()
        {
            new() { Name = "entryId", Type = "Edm.String", Key = true, Filterable = true, Retrievable = true },
            new() { Name = "tenantId", Type = "Edm.String", Filterable = true, Facetable = true, Retrievable = true },
            new() { Name = "legalCaseId", Type = "Edm.String", Filterable = true, Facetable = true, Retrievable = true },
            new() { Name = "createdOn", Type = "Edm.DateTimeOffset", Filterable = true, Sortable = true, Retrievable = true },
            new() { Name = "updatedOn", Type = "Edm.DateTimeOffset", Filterable = true, Sortable = true, Retrievable = true },
            new() { Name = "content", Type = "Edm.String", Searchable = true, Retrievable = true },
            new()
            {
                Name = "embedding",
                Type = "Collection(Edm.Single)",
                Searchable = true,
                Retrievable = true,
                Dimensions = 1536,
                VectorSearchProfile = "default-vector-profile"
            }
        };

        public VectorSearchConfig VectorSearch { get; set; } = new()
        {
            Algorithms = new List<VectorSearchAlgorithm>
        {
            new()
            {
                Name = "hnsw-vector-config",
                Kind = "hnsw",
                HnswParameters = new HnswParams
                {
                    Metric = "cosine",
                    M = 4,
                    EfConstruction = 400,
                    EfSearch = 500
                }
            }
        },
            Profiles = new List<VectorSearchProfile>
        {
            new()
            {
                Name = "default-vector-profile",
                Algorithm = "hnsw-vector-config"
            }
        }
        };

        /*public SemanticConfig Semantic { get; set; } = new()
        {
            Configurations = new List<SemanticProfile>
        {
            new()
            {
                Name = "semantic-config",
                PrioritizedFields = new SemanticFieldPrioritization
                {
                    TitleField = new() { FieldName = "legalCaseId" },
                    PrioritizedContentFields = new() { new() { FieldName = "content" } },
                    PrioritizedKeywordsFields = new() { new() { FieldName = "tenantId" } }
                }
            }
        }
        };*/
    }
}

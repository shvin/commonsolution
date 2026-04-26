using Azure.Data.Tables;
using CS.Base.Utilities;
using CS.Infrastructure.AzureTableStorage.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Infra.OpenAI.Entities
{
    public class OpenAICostLogEntity : BaseTableEntity
    {
        public string PublicId { get; set; } = default!;
        public string EntityPublicId { get; set; } = default!;
        public string? ExecutionId { get; set; }
        public string? CommandName { get; set; }
        public string? CorrelationId { get; set; }
        public string Model { get; set; } = default!;
        public string Endpoint { get; set; } = default!;

        public int PromptTokens { get; set; }
        public int CachedPromptTokens { get; set; }
        public int CompletionTokens { get; set; }
        public int TotalTokens => PromptTokens + CompletionTokens;
        public double PromptCostUsd { get; set; }
        public double CachedPromptCostUsd { get; set; }
        public double CompletionCostUsd { get; set; }
        public double TotalCostUsd => PromptCostUsd + CachedPromptCostUsd + CompletionCostUsd;

        // 🔗 Blob references
        public string RequestBlobUri { get; set; } = default!;
        public string ResponseBlobUri { get; set; } = default!;
        public static OpenAICostLogEntity CreateNew(string saaSTenantId, string casePublicId, string createdBy = "system")
        {
            var publicId = PublicIdGenerator.GenerateWithTimestamp("OCL");

            var entity = new OpenAICostLogEntity
            {
                CreatedBy = createdBy,
                CreatedOn = DateTime.UtcNow
            };

            entity.SetGeneratedKeysWithPublicId(partitionKey: saaSTenantId, publicId: publicId);

            return entity;
        }
    }    
}

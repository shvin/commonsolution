using CS.Base.Domain.Case;
using CS.Base.Domain.Llm.Models;
using CS.Base.Enums;
using CS.Base.Utilities;
using CS.Infrastructure.AzureTableStorage.Entities;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.LegalGenie.Entities
{
    public class LegalCaseExtractionEntity : BaseTableEntity
    {
        public string PublicId { get; set; } = default!;

        // Domain identifiers
        public string CasePublicId { get; set; } = default!;
        public string ExtractionRunId { get; set; } = default!;

        // JSON payloads
        public string ExtractedCaseJson { get; set; } = default!;
        public string RawJson { get; set; } = default!; // full LLM output

        // Indexed / queryable fields
        public string ExtractionStatus { get; set; } = default!;
        public double ConfidenceScore { get; set; }
        public string RecommendedAction { get; set; } = default!;
        
        // Convenience accessor (NOT stored)
        [IgnoreDataMember]
        public AIExtractedCase ExtractedCase
        {
            get => JsonConvert.DeserializeObject<AIExtractedCase>(ExtractedCaseJson)!;
            set => ExtractedCaseJson = JsonConvert.SerializeObject(value);
        }

        //public ExtractionStatus Status { get; set; } // Partial / Complete        
        public static LegalCaseExtractionEntity CreateNew(string saaSTenantId, string createdBy)
        {
            var publicId = PublicIdGenerator.GenerateWithTimestamp("LCX");

            var entity = new LegalCaseExtractionEntity
            {
                PublicId = publicId,
                CreatedBy = createdBy,
            };

            entity.SetGeneratedKeysWithPublicId(partitionKey: saaSTenantId, publicId: publicId);

            return entity;
        }
    }
}

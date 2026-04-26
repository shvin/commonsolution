using CS.Base.Utilities;
using CS.Common;
using CS.Infrastructure.AzureTableStorage.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.LegalGenie.Entities
{
    public class LegalCaseDiaryEntity : BaseTableEntity
    {
        public string PublicId { get; set; } = default!;
        public string? LegalCasePublicId { get; set; }
        public string Content { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string AISummary { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string ProceduralStage { get; set; } = string.Empty;
        public string KeyLegalImplication { get; set; } = string.Empty;
        public string RiskLevel { get; set; } = string.Empty;
        public string RecommendedActionsJson { get; set; } = "[]";
        public string DeadlineOrNextDate { get; set; } = string.Empty;
        public string ConfidenceLevel { get; set; } = string.Empty;
        public bool IsUrgent { get; set; } = false;
        public string NextActionDate { get; set; } = string.Empty;
        public bool IsProcessing { get; set; } = true;

        public static LegalCaseDiaryEntity CreateNew(string saaSTenantId, string casePublicId, string createdBy)
        {
            var publicId = PublicIdGenerator.GenerateWithTimestamp("LCD");

            var entity = new LegalCaseDiaryEntity
            {
                PublicId = publicId,
                CreatedBy = createdBy,
                CreatedOn = DateTime.UtcNow,
                LegalCasePublicId = casePublicId
            };
            
            entity.SetGeneratedKeysWithPublicId(partitionKey: saaSTenantId, publicId: publicId);
            
            return entity;
        }
    }
}

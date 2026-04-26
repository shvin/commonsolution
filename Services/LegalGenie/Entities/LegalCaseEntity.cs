using CS.Base.Enums;
using CS.Base.Interfaces;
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
    public class LegalCaseEntity : BaseTableEntity
    {
        public string PublicId { get; set; } = default!;

        // Workflow & lifecycle
        public string? SetupFailureReason { get; set; }
        public CaseSetupWorkflowStatus CaseSetupWorkflowStatus { get; set; }
        public CaseLifecycleStatus CaseLifecycleStatus { get; set; } = CaseLifecycleStatus.Draft;
        public CaseProceduralStage? CaseProceduralStage { get; set; } = default!;

        // Source
        public CaseSource Source { get; set; } = CaseSource.Manual;
        public string SourceDocument { get; set; } = default!;

        // Canonical (human-approved or high-confidence)
        public string CaseNumber { get; set; } = default!;
        public string CaseTitle { get; set; } = default!;
        public string CauseTitle { get; set; } = default!;
        public string CourtName { get; set; } = default!;
        public string? CourtLocation { get; set; }
        public string? JurisdictionType { get; set; } // Arbitration / Civil / Criminal

        // Classification (stable tags)
        public string? CaseCategory { get; set; }     // Civil / Criminal
        public string? CaseSubType { get; set; }      // Arbitration

        // AI extraction summary
        public bool IsAIExtracted { get; set; }
        public double? AIConfidenceScore { get; set; }
        public ExtractionStatus ExtractionStatus { get; set; } // Partial / Complete / Failed
        public string? RecommendedAction { get; set; } // Require human review

        public string LinkedCaseNumber { get; set; } = default!;
        /*public string CaseType { get; set; } = default!;*/ // REPLACED by CaseCategory
        /*public string JudgeName { get; set; } = default!;*/ // CAN be removed becuase not in llm-generated data model

        public static LegalCaseEntity CreateNew(string saaSTenantId, string createdBy)
        {
            var publicId = PublicIdGenerator.GenerateWithTimestamp("LCE");

            var entity = new LegalCaseEntity
            {
                PublicId = publicId,
                CreatedBy = createdBy,
            };

            entity.SetGeneratedKeysWithPublicId(partitionKey: saaSTenantId, publicId: publicId);

            return entity;
        }
    }
}

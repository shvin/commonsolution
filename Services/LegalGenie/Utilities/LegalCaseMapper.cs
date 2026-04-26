using CS.Base.Domain.Case;
using CS.Services.LegalGenie.Entities;
using Microsoft.Graph.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace CS.Services.LegalGenie.Utilities
{
    public static class LegalCaseMapper
    {
        public static LegalCaseDto CaseEntityToDto(LegalCaseEntity entity)
        {
            return new LegalCaseDto
            {
                PublicId = entity.PublicId,
                Source = entity.Source,
                CaseTitle = entity.CaseTitle,
                CaseNumber = entity.CaseNumber,
                /*CaseType = entity.CaseType,
                CourtName = entity.CourtName,
                JudgeName = entity.JudgeName,
                Status = entity.Status,
                FilingDate = entity.FilingDate,
                JudgmentDate = entity.JudgmentDate,
                DecretalAmount = entity.DecretalAmount,
                InterestRate = entity.InterestRate,
                CostsAwarded = entity.CostsAwarded,
                CreatedOn = entity.CreatedOn*/
            };
        }
        public static LegalCaseDiaryEntryDto CaseDiaryEntityToDto(LegalCaseDiaryEntity entity)
        {
            return new LegalCaseDiaryEntryDto
            {
                PublicId = entity.PublicId,
                LegalCasePublicId = entity.LegalCasePublicId,
                Content = entity.Content,
                Title = entity.Title,
                AISummary = entity.AISummary,
                Category = entity.Category,
                IsUrgent = entity.IsUrgent,
                NextActionDate = entity.NextActionDate,
                IsProcessing = entity.IsProcessing,
                ProceduralStage = entity.ProceduralStage,
                KeyLegalImplication = entity.KeyLegalImplication,
                RiskLevel = entity.RiskLevel,
                RecommendedActions = 
                    JsonSerializer.Deserialize<List<string>>(entity.RecommendedActionsJson) ?? new(),
                DeadlineOrNextDate = entity.DeadlineOrNextDate,
                ConfidenceLevel = entity.ConfidenceLevel,
                UpdatedBy = entity.UpdatedBy,
                CreatedOn = entity.CreatedOn,
                CreatedBy = entity.CreatedBy,
                UpdatedOn = entity.UpdatedOn
            };
        }
    }
    public static class DiaryMappingExtensions
    {
        public static List<string> CopyActions(this List<string>? source)
            => source?.ToList() ?? new List<string>();
    }

}

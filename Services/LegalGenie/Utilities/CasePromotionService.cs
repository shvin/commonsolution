using CS.Base.Domain.Case;
using CS.Base.Helpers.Case;
using CS.Services.LegalGenie.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.LegalGenie.Utilities
{
    public class CasePromotionService
    {
        public PromotionResult Promote(AIExtractedCase extracted, LegalCaseEntity targetCase)
        {
            var result = new PromotionResult();

            foreach (var rule in CasePromotionRules.Rules)
            {
                var (value, confidence) =
                    ExtractValue(extracted, rule.FieldPath);

                if (value is null)
                    continue;

                if (confidence >= rule.AutoPromoteThreshold)
                {
                    Apply(targetCase, rule.FieldPath, value);
                    result.AnyPromoted = true;
                    result.PromotedFields.Add(rule.FieldPath);
                }
                else if (confidence >= rule.ReviewThreshold)
                {
                    result.RequiresHumanReview = true;
                    result.ReviewRequiredFields.Add(rule.FieldPath);
                }
            }

            return result;
        }

        // 🔍 Reads Value + Confidence using known paths
        private static (string? value, double confidence)
            ExtractValue(AIExtractedCase extracted, string path)
        {
            return path switch
            {
                "CaseIdentity.CaseNumber" =>
                    (extracted.CaseIdentity.CaseNumber.Value.Value,
                     extracted.CaseIdentity.CaseNumber.Confidence),

                "CaseIdentity.CaseTitle" =>
                    (extracted.CaseIdentity.CaseTitle.Value.Value,
                     extracted.CaseIdentity.CaseTitle.Confidence),

                "CaseIdentity.CauseTitle" =>
                    (extracted.CaseIdentity.CauseTitle.Value.Value,
                     extracted.CaseIdentity.CauseTitle.Confidence),

                "Court.Name" =>
                    (extracted.Court.Name?.Value.Value,
                     extracted.Court.Name?.Confidence ?? 0),

                "Court.JurisdictionType" =>
                    (extracted.Court.JurisdictionType?.Value.Value,
                     extracted.Court.JurisdictionType?.Confidence ?? 0),

                "Classification.Category" =>
                    (extracted.Classification.Category?.Value.Value,
                     extracted.Classification.Category?.Confidence ?? 0),

                _ => (null, 0)
            };
        }

        // ✍️ Writes canonical snapshot
        private static void Apply(LegalCaseEntity target, string path, string value)
        {
            switch (path)
            {
                case "CaseIdentity.CaseNumber":
                    target.CaseNumber = value;
                    break;
                case "CaseIdentity.CaseTitle":
                    target.CaseTitle = value;
                    break;
                case "CaseIdentity.CauseTitle":
                    target.CauseTitle = value;
                    break;
                case "Court.Name":
                    target.CourtName = value;
                    break;
                case "Court.JurisdictionType":
                    target.JurisdictionType = value;
                    break;
                case "Classification.Category":
                    target.CaseCategory = value;
                    break;
            }
        }
    }
}

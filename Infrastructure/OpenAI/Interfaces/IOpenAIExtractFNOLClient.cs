using CS.Base.Domain.Claim;
using CS.Infra.OpenAI.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Infra.OpenAI.Interfaces
{
    public interface IOpenAIExtractFNOLClient
    {
        Task<FNOLClaimEntity> ExtractClaimFromDocumentTextAsync(string documentText);
        Task<ClaimScore> ScoreClaimAsync(string claimText);
        Task<ClaimScore> CoverageCheckAsync(string claimText);
        Task<ClaimScore> WitnessStatementAssessmentAsync(string claimText);
        Task<ClaimScore> SubrogationAssessmentAsync(string claimText);
        Task<ClaimScore> CalculateClaimMetricsAsync(string claimText, Dictionary<string, object> metricSchemas);
    }
}

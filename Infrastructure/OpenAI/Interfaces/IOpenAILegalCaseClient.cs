using CS.Base.Domain.Case;
using CS.Base.Domain.Claim;
using CS.Base.Enums;
using CS.Infra.OpenAI.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Infra.OpenAI.Interfaces
{
    public interface IOpenAILegalCaseClient
    {
        Task<DiaryEntryAISummaryDTO> SummarizeDiaryEntryAsync(string diaryEntryContent);
        Task<AIExtractedCase> ExtractCaseAsync(string caseCreationContent);
        Task<LegalClauseRedraftDTO> RedraftClauseAsync(string clauseText);
        Task<ClauseEditResultDTO> EditClauseAsync(string clauseText, ClauseEditType editType);
        Task<CaseAnalysisResult> SummarizeAsync(string documentText);
        Task<CaseUIAnalysisResult> GenerateUIJSONAsync(string caseAnalysisResult);
    }
}

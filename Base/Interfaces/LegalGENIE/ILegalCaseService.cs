using CS.Base.Domain.Case;
using CS.Base.Domain.DocumentPreProcessing;
using CS.Base.Enums;
using CS.Infra.OpenAI.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace CS.Base.Interfaces.LegalGENIE
{
    public interface ILegalCaseService
    {
        Task<string> CreateMaualCaseAsync(string saaSTenantId, string createdBy, AddCaseRequest caseRequest);
        //Task UploadDocumentAsync(string tenantId, LegalCaseDocumentEntity documentUploadEntity);
        Task<(string casePublicId, string documentPublicId)> CreateCaseWithDocumentAsync(string saaSTenantId, string uploadedBy, string documentName);
        Task<IEnumerable<LegalCaseDto>> GetAllCasesAsync(string saaSTenantId);
        Task<LegalCaseDto> GetCaseSummaryAsync(string saaSTenantId, string casePublicId);
        Task<bool> DeleteCaseAsync(string saaSTenantId, string casePublicId);
        Task<IEnumerable<LegalCaseAttachmentDto>> GetAllCaseDocumentsAsync(string saaSTenantId, string caseRowKey);
        /*Task SetStatusLegalCaseAsync(string saaSTenantId, string publicId, string updatedBy, string newStatus);*/
        Task InvalidateCaseAsync(string saaSTenantId, string casePublicId, string updatedBy);
        Task SetWorkflowIdAsync(string saaSTenantId, string casePublicId, string workflowPublicId, string updatedBy);
        Task ProcessAndStoreLegalCaseAsync(string saaSTenantId, string casePublicId, string updatedBy, AIExtractedCase extractedCase, ExtractedCase newCase);
        Task<(string diaryEntryRowKey, string diaryEntryPublicId)> AddDiaryEntryToCaseAsync(string saaSTenantId, string casePublicId, string createdBy, string diaryEntryContent);
        Task UpdateDiaryEntryToCaseAsync(string saaSTenantId, string caseDiaryPublicId, string diaryEntryContent);
        Task UpdateDiaryEntrySummaryAsync(string saaSTenantId, string caseDiaryRowKey, DiaryEntryAISummaryDTO deAISummaryDTO);
        Task<List<LegalCaseDiaryEntryDto>> GetAllCaseDiaryEntriesAsync(string saaSTenantId, string casePublicId);
        Task<LegalCaseDiaryEntryDto> GetCaseDiaryEntryAsync(string saaSTenantId, string caseDiaryPublicId);
        Task<List<JsonElement>> SearchTenantDiariesAsync(string indexName, string saaSTenantId, string query, string? dateFilter = null);
        Task<string> AttachDocumentToCaseAsync(string saaSTenantId, string casePublicId, string uploadedBy, string documentName);
        Task<string> SetDocumentToIndexingAsync(string saaSTenantId, string documentPublicId, string workflowExecutionPublicId);
        Task<string> SetDocumentToIndexedAsync(string saaSTenantId, string casePublicId, string documentPublicId);
        Task SetCaseToQueryingReadyAsync(string saaSTenantId, string casePublicId);
        Task UpdateSetupStatusAsync(string saaSTenantId, string casePublicId, CaseSetupWorkflowStatus status, string updatedBy, string? error);
    }
}

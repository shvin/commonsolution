using CS.Infra.LegalGenie.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Infra.Repository.LegalGenie
{
    public interface ICaseRepository
    {
        // Legal Case Operations
        Task<LegalCaseEntity?> GetAsync(string tenantId, string caseId);
        Task<IEnumerable<LegalCaseEntity>> GetAllAsync(string tenantId);
        Task AddOrUpdateAsync(LegalCaseEntity entity); // ✅ Recommended
        Task DeleteAsync(string tenantId, string caseId);

        // CaseProcessingRequest
        Task<List<DocumentUploadEntity>> GetCaseProcessingRequestsAsync(string tenantId, string uploadedBy);
        Task AddCaseProcessingRequestAsync(DocumentUploadEntity caseProcessingRequest);

        /*// Hearings
        Task<List<HearingEntity>> GetHearingsAsync(string caseId);
        Task AddHearingAsync(HearingEntity hearing);

        // Documents
        Task<List<CaseDocumentEntity>> GetDocumentsAsync(string caseId);
        Task AddDocumentAsync(CaseDocumentEntity document);

        // Parties
        Task<List<CasePartyEntity>> GetPartiesAsync(string caseId);
        Task AddPartyAsync(CasePartyEntity party);

        // Tasks
        Task<List<CaseTaskEntity>> GetTasksAsync(string caseId);
        Task AddTaskAsync(CaseTaskEntity task);

        // Communications
        Task<List<CaseCommunicationEntity>> GetCommunicationsAsync(string caseId);
        Task AddCommunicationAsync(CaseCommunicationEntity comm);*/
    }
}

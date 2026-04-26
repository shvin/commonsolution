using CS.Infra.WorkflowEngine.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Infra.WorkflowEngine.Repository
{
    public interface IWorkflowRepository
    {
        // Legal Case Operations
        Task<WorkflowExecutionEntity?> GetAsync(string tenantId, string workflowId);
        Task<IEnumerable<WorkflowExecutionEntity>> GetAllAsync(string tenantId);
        Task AddOrUpdateAsync(WorkflowExecutionEntity entity); // ✅ Recommended
        Task DeleteAsync(string tenantId, string workflowId);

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

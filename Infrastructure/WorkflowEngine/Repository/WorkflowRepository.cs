using CS.Infra.WorkflowEngine.Entities;
using CS.Infrastructure.AzureTableStorage;
using CS.Infrastructure.AzureTableStorage.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Infra.WorkflowEngine.Repository
{
    public class WorkflowRepository : IWorkflowRepository
    {
        private readonly ITableRepository<WorkflowExecutionEntity> _repo;

        public WorkflowRepository(ITableRepositoryFactory factory)
        {
            _repo = factory.GetRepository<WorkflowExecutionEntity>();
        }

        public async Task<WorkflowExecutionEntity?> GetAsync(string tenantId, string caseId)
        {
            return await _repo.GetAsync(tenantId, caseId);
        }

        public async Task<IEnumerable<WorkflowExecutionEntity>> GetAllAsync(string tenantId)
        {
            //return await _repo.GetByPartitionAsync(tenantId);
            return await _repo.GetAllAsync(tenantId);           // ✔ Works
        }

        public async Task AddOrUpdateAsync(WorkflowExecutionEntity entity)
        {
            await _repo.UpsertAsync(entity);
        }

        public async Task DeleteAsync(string tenantId, string caseId)
        {
            await _repo.DeleteAsync(tenantId, caseId);
        }
    }
}

using CS.Infra.LegalGenie.Entities;
using CS.Infra.Repository.LegalGenie;
using CS.Infrastructure.AzureTableStorage;
using CS.Infrastructure.AzureTableStorage.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Infra.LegalGenie.Repository
{
    public class CaseRepository : ICaseRepository
    {
        private readonly ITableRepository<LegalCaseEntity> _repo;

        public CaseRepository(ITableRepositoryFactory factory)
        {
            _repo = factory.GetRepository<LegalCaseEntity>("LegalCases");
        }

        public async Task<LegalCaseEntity?> GetAsync(string tenantId, string caseId)
        {
            return await _repo.GetAsync(tenantId, caseId);
        }

        public async Task<IEnumerable<LegalCaseEntity>> GetAllAsync(string tenantId)
        {
            return await _repo.GetByPartitionAsync(tenantId);
        }

        public async Task AddOrUpdateAsync(LegalCaseEntity entity)
        {
            await _repo.UpsertAsync(entity);
        }

        public async Task DeleteAsync(string tenantId, string caseId)
        {
            await _repo.DeleteAsync(tenantId, caseId);
        }
    }
}

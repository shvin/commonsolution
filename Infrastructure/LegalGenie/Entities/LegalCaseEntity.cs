using CS.Base.Interfaces;
using CS.Infrastructure.AzureTableStorage.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Infra.LegalGenie.Entities
{
    public class LegalCaseEntity : BaseTableEntity
    {
        public string CaseTitle { get; set; } = default!;
        public string CaseNumber { get; set; } = default!;
        public string CaseType { get; set; } = default!;
        public string CourtName { get; set; } = default!;
        public string JudgeName { get; set; } = default!;
        public string Status { get; set; } = default!;
        public DateTime FilingDate { get; set; } = DateTime.UtcNow;
        public DateTime JudgmentDate { get; set; } = DateTime.UtcNow;
        public double DecretalAmount { get; set; }
        public double InterestRate { get; set; }
        public double CostsAwarded { get; set; }

        public static LegalCaseEntity CreateNew(string tenantId, string createdBy)
        {
            return new LegalCaseEntity
            {
                PartitionKey = tenantId,
                RowKey = GenerateRowKey("case"),
                CreatedBy = createdBy,
                CreatedOn = DateTime.UtcNow, // ✅ Utc
                FilingDate = DateTime.UtcNow, // ✅ Utc
                JudgmentDate = DateTime.UtcNow, // ✅ Utc
                Status = "Open"
            };
        }
    }
}

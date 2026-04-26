using CS.Infrastructure.AzureTableStorage.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Billing.Entities
{
    public class TenantWalletLedgerEntity : BaseTableEntity
    {
        // ---- Identity ----
        public string TenantId { get; set; }
        public string WalletPublicId { get; set; }

        // ---- Amounts ----
        public double Amount { get; set; }        // +credit / -debit
        public double BalanceAfter { get; set; }  // optional but very useful
        public string Currency { get; set; } = "USD";

        // ---- Reason & traceability ----
        public string EntryType { get; set; } = default!;
        // e.g. CREDIT, AI_USAGE, REFUND, ADJUSTMENT

        public string Provider { get; set; } = string.Empty;
        public string ModelOrService { get; set; } = string.Empty;

        // ---- Workflow linkage ----
        public string? ExecutionId { get; set; }
        public string? EntityPublicId { get; set; }   // Claim / Case
        public string? CommandName { get; set; }

        // ---- Metadata ----
        public DateTimeOffset OccurredAtUtc { get; set; }

        public TenantWalletLedgerEntity() { }

        public TenantWalletLedgerEntity(string tenantId)
        {
            TenantId = tenantId;
            PartitionKey = tenantId;
            RowKey = BaseTableEntity.GenerateRowKey("WLD");
            OccurredAtUtc = DateTimeOffset.UtcNow;
        }
    }
}

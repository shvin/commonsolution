using CS.Base.Utilities;
using CS.Infrastructure.AzureTableStorage.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Infrastructure.Common.Entities
{
    public class ProcessingUsageLogEntity : BaseTableEntity
    {
        public string PublicId { get; set; } = default!;

        // ---- Who / what / where ----
        public string AppName { get; set; } = default!;
        public string EntityPublicId { get; set; } = default!;     // ClaimId / CaseId
        public string ExecutionId { get; set; } = default!;
        public string CommandName { get; set; } = default!;

        // ---- Provider info ----
        public string Provider { get; set; } = default!;
        public string Operation { get; set; } = default!;
        public string ModelOrService { get; set; } = default!;

        // ---- Usage ----
        public int InputUnits { get; set; }
        public int CachedUnits { get; set; }
        public int OutputUnits { get; set; }        
        public int TotalUnits => InputUnits + CachedUnits + OutputUnits;
        public double InputUnitsCostUsd { get; set; }
        public double CachedUnitsCostUsd { get; set; }
        public double OutputUnitsCostUsd { get; set; }
        public double TotalCostUsd => InputUnitsCostUsd + CachedUnitsCostUsd + OutputUnitsCostUsd;

        // ---- Payload references ----
        public string RequestBlobUri { get; set; } = default!;
        public string ResponseBlobUri { get; set; } = default!;

        public string? CorrelationId { get; set; }

        public static ProcessingUsageLogEntity CreateNew(string saaSTenantId, string casePublicId, string createdBy = "system")
        {
            var publicId = PublicIdGenerator.GenerateWithTimestamp("PUL");

            var entity = new ProcessingUsageLogEntity
            {
                CreatedBy = createdBy,
                CreatedOn = DateTime.UtcNow
            };

            entity.SetGeneratedKeysWithPublicId(partitionKey: saaSTenantId, publicId: publicId);

            return entity;
        }

    }
}

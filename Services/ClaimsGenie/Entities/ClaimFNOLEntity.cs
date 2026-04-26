using CS.Base.Domain.Claim;
using CS.Base.Utilities;
using CS.Infrastructure.AzureTableStorage.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.ClaimsGenie.Entities
{
    public class ClaimFNOLEntity : BaseTableEntity
    {
        public string PublicId { get; set; } = default!;
        public string ClaimNumber { get; set; } = default!;
        public string InsuredName { get; set; } = default!;
        public string Company { get; set; } = default!;
        public string LossAddress { get; set; } = default!;
        public string PhoneNumber { get; set; }
        public string EmailAddress { get; set; }
        public string PolicyNumber { get; set; } = default!;
        public DateTime LossDate { get; set; } = DateTime.UtcNow;
        
        // Supporting Documents
        public bool PhotosAttached { get; set; }
        public bool InvoiceAttached { get; set; }
        public bool PoliceReportAttached { get; set; }

        // Claim Info
        public string ClaimType { get; set; }
        public string CoverageCategory { get; set; }
        public string PreferredContactMethod { get; set; }

        // Declaration
        public string DeclarationSignature { get; set; }
        public DateTime? DeclarationDate { get; set; }
        public string ItemsInvolved { get; set; } = default!;
        public string Injuries { get; set; } = default!;
        public string Witnesses { get; set; } = default!;
        public string Source { get; set; } = default!;
        public string Status { get; set; } = default!;
        public static ClaimFNOLEntity CreateNew(string saaSTenantId, string createdBy)
        {
            var publicId = PublicIdGenerator.GenerateWithTimestamp("CCL");

            var entity = new ClaimFNOLEntity
            {
                PublicId = publicId,
                CreatedBy = createdBy,
                CreatedOn = DateTime.UtcNow
            };

            entity.SetGeneratedKeysWithPublicId(partitionKey: saaSTenantId, publicId: publicId);

            return entity;
        }
    }
}

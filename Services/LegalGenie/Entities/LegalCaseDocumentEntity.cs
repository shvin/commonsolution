using CS.Base.Utilities;
using CS.Common;
using CS.Infrastructure.AzureTableStorage.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.LegalGenie.Entities
{
    public class LegalCaseDocumentEntity : BaseTableEntity
    {
        /*public string SaaSTenantId { get; set; } = default!;*/
        public string PublicId { get; set; } = default!;
        public string? LegalCasePublicId { get; set; }
        public string FileUrl { get; set; } = string.Empty;    // Blob Storage URL or path
        public string FileName { get; set; } = string.Empty;
        public string ContentType { get; set; } = "application/pdf";
        public string WorkflowExecutionPublicId { get; set; } = string.Empty;
        public Boolean IsIndexed { get; set; } = false;

        public static LegalCaseDocumentEntity CreateNew(string saaSTenantId, string casePublicId, string uploadedBy)
        {
            var publicId = PublicIdGenerator.GenerateWithTimestamp("LCD");

            var entity = new LegalCaseDocumentEntity
            {
                PublicId = publicId,
                CreatedBy = uploadedBy,
                CreatedOn = DateTime.UtcNow,
                LegalCasePublicId = casePublicId
            };
            
            entity.SetGeneratedKeysWithPublicId(partitionKey: saaSTenantId, publicId: publicId);
            
            return entity;
        }
    }
}

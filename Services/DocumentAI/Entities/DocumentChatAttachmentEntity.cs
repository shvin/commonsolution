using CS.Base.Enums;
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
    public class DocumentChatAttachmentEntity : BaseTableEntity
    {
        public string PublicId { get; set; } = default!;
        public string? DocumentChatPublicId { get; set; }
        public string FileUrl { get; set; } = string.Empty;    // Blob Storage URL or path
        public string FileName { get; set; } = string.Empty;
        public string ContentType { get; set; } = "application/pdf";
        public string WorkflowExecutionPublicId { get; set; } = string.Empty;
        public Boolean IsIndexed { get; set; } = false;
        public ExtractionStatus IndexingStatus { get; set; } = ExtractionStatus.Queued;
        public string IndexingError { get; set; } = string.Empty;
        public static DocumentChatAttachmentEntity CreateNew(string saaSTenantId, string docChatPublicId, string uploadedBy)
        {
            var publicId = PublicIdGenerator.GenerateWithTimestamp("DAT");

            var entity = new DocumentChatAttachmentEntity
            {
                PublicId = publicId,
                CreatedBy = uploadedBy,
                CreatedOn = DateTime.UtcNow,
                DocumentChatPublicId = docChatPublicId
            };
            
            entity.SetGeneratedKeysWithPublicId(partitionKey: saaSTenantId, publicId: publicId);
            
            return entity;
        }
    }
}

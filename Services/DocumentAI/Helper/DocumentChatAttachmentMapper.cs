using CS.Base.Domain.DocumentAI;
using CS.Services.LegalGenie.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.DocumentAI.Helper
{
    public static class DocumentChatAttachmentMapper
    {
        public static DocumentChatAttachmentDto ToDto(this DocumentChatAttachmentEntity entity)
        {
            return new DocumentChatAttachmentDto
            {
                PublicId = entity.PublicId,
                DocumentChatPublicId = entity.DocumentChatPublicId,
                FileUrl = entity.FileUrl,
                FileName = entity.FileName,
                ContentType = entity.ContentType,
                WorkflowExecutionPublicId = entity.WorkflowExecutionPublicId,
                IsIndexed = entity.IsIndexed,
                IndexingStatus = entity.IndexingStatus,
                IndexingError = entity.IndexingError,
                CreatedOn = entity.CreatedOn,
                CreatedBy = entity.CreatedBy
            };
        }
    }
}

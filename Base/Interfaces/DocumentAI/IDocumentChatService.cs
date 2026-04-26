using CS.Base.Domain.DocumentAI;
using CS.Base.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Interfaces.DocumentAI
{
    public interface IDocumentChatService
    {
        Task<string> CreateAsync(string saaSTenantId, string createdBy);
        Task<Boolean> UpdateTitleAsync(string saaSTenantId, string documentChatPublicId, string question);
        Task<List<DocumentChatDto>> GetDocumentChats(string saaSTenantId);
        Task<string> AttachDocumentToDocChatAsync(string saaSTenantId, string docChatPublicId, string uploadedBy, string documentName);
        Task UpdateIndexingStatusAsync(string saaSTenantId, string docChatAttachmentPublicId, ExtractionStatus status, string updatedBy, string? error);
        Task<List<DocumentChatAttachmentDto>> GetAttachments(string saaSTenantId, string documentChatPublicId);
        Task<DocumentChatAttachmentDto> GetAttachment(string saaSTenantId, string documentChatPublicId, string documentChatAttachmentPublicId);
    }
}

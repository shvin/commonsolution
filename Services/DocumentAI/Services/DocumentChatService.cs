using CS.Infra.OpenAI.Models;
using CS.Infrastructure.AzureTableStorage.Entities;
using CS.Infrastructure.AzureTableStorage.Interfaces;
using CS.Infrastructure.AzureTableStorage.Helpers;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CS.Base.Domain.Case;
using System.Text.Json;
using CS.Base.Interfaces.LegalGENIE;
using CS.Base.Domain.DocumentPreProcessing;
using Microsoft.Graph.Models;
using CS.Base.Enums;
using CS.Base.Interfaces.Workflow;
using EntityType = CS.Base.Enums.EntityType;
using CS.Base.Domain.Workflow;
using Microsoft.Graph.Models.IdentityGovernance;
using Newtonsoft.Json;
using JsonSerializer = System.Text.Json.JsonSerializer;
using CS.Base.Common;
using CS.Base.Domain.DocumentExtraction;
using CS.Services.DocumentAI.Entities;
using CS.Base.Interfaces.DocumentAI;
using CS.Services.LegalGenie.Entities;
using CS.Services.DocumentAI.Helper;
using CS.Base.Domain.DocumentAI;

namespace CS.Services.DocumentAI.Services
{
    public class DocumentChatService : IDocumentChatService
    {
        private readonly IEntityService<DocumentChatEntity> _docuChatService;
        private readonly IEntityService<DocumentChatAttachmentEntity> _docuChatAttachmentService;
        private readonly ILogger<DocumentChatService> _logger;
        public DocumentChatService(
            IEntityService<DocumentChatEntity> docuChatService
            , IEntityService<DocumentChatAttachmentEntity> docuChatAttachmentService
            , ILogger<DocumentChatService> logger)
        {
            //_workflowAuditService = workflowAuditService;
            _docuChatService = docuChatService;
            _docuChatAttachmentService = docuChatAttachmentService;
            _logger = logger;
        }
        public async Task<string> CreateAsync(string saaSTenantId, string createdBy)
        {
            var newDocuChat = DocumentChatEntity.CreateNew(saaSTenantId, createdBy);

            await _docuChatService.UpsertAsync(newDocuChat);

            _logger.LogInformation($"✔ New DocuChat {newDocuChat.RowKey} created for tenant {saaSTenantId}");

            return newDocuChat.PublicId;
        }
        public async Task<Boolean> UpdateTitleAsync(string saaSTenantId, string documentChatPublicId, string question)
        {
            var tuple = await _docuChatService.QuerySingleAsync(saaSTenantId, r => r.PublicId == documentChatPublicId);

            if (tuple is null)
                return false;

            DocumentChatTitleHelper.UpdateFromQuestionIfDefault(tuple, question);

            await _docuChatService.UpsertAsync(tuple);

            _logger.LogInformation($"✔ Title of DocuChat {tuple.PublicId} in tenant {saaSTenantId} updated with {tuple.Title}");

            return true;
        }
        public async Task<List<DocumentChatDto>> GetDocumentChats(string saaSTenantId)
        {
            var listDocChats = await _docuChatService.GetAllAsync(saaSTenantId);
            listDocChats = listDocChats.OrderByDescending(d => d.CreatedOn).ToList();

            List<DocumentChatDto> listDocChatsDto = new List<DocumentChatDto>();

            foreach (DocumentChatEntity docChat in listDocChats)
            {
                listDocChatsDto.Add(DocumentChatMapper.ToDto(docChat));
            }

            return listDocChatsDto;
        }
        public async Task<string> AttachDocumentToDocChatAsync(string saaSTenantId, string docChatPublicId, string uploadedBy, string documentName)
        {
            var newDocChatAttachment = DocumentChatAttachmentEntity.CreateNew(saaSTenantId, docChatPublicId, uploadedBy);
            newDocChatAttachment.FileName = documentName;
            newDocChatAttachment.DocumentChatPublicId = docChatPublicId;

            await _docuChatAttachmentService.UpsertAsync(newDocChatAttachment);

            _logger.LogInformation($"Document {newDocChatAttachment.PublicId} attached to {docChatPublicId}");

            return newDocChatAttachment.PublicId;
        }
        public async Task UpdateIndexingStatusAsync(string saaSTenantId, string docChatAttachmentPublicId, ExtractionStatus status, string updatedBy, string? error)
        {
            var tuple = await _docuChatAttachmentService.QuerySingleAsync(saaSTenantId, r => r.PublicId == docChatAttachmentPublicId);

            if (tuple is null)
                return;

            _logger.LogInformation($"Marking Attachment {docChatAttachmentPublicId} to {status}");

            tuple.IndexingStatus = status;

            if (status == ExtractionStatus.Complete ||
                status == ExtractionStatus.Partial ||
                status == ExtractionStatus.Failed)
            {
                _logger.LogInformation($"Marking IsIndexed status of Attachment {docChatAttachmentPublicId} to true");
                tuple.IsIndexed = true;
            }

            if (!string.IsNullOrEmpty(error))
                tuple.IndexingError = error;

            await _docuChatAttachmentService.UpsertAsync(tuple);
        }
        public async Task<List<DocumentChatAttachmentDto>> GetAttachments(string saaSTenantId, string documentChatPublicId)
        {
            var docChatAttachments = 
                (await _docuChatAttachmentService.QueryAsync(
                    saaSTenantId,
                    d => d.DocumentChatPublicId == documentChatPublicId)
                ).OrderByDescending(d => d.CreatedOn).ToList();

            List<DocumentChatAttachmentDto> listDocChatAttachmentsDto = new List<DocumentChatAttachmentDto>();

            foreach (DocumentChatAttachmentEntity docChatAttachment in docChatAttachments)
            {
                listDocChatAttachmentsDto.Add(DocumentChatAttachmentMapper.ToDto(docChatAttachment));
            }

            return listDocChatAttachmentsDto;
        }
        public async Task<DocumentChatAttachmentDto> GetAttachment(string saaSTenantId, string documentChatPublicId, string docChatAttachmentPublicId)
        {
            var tuple = await _docuChatAttachmentService.QuerySingleAsync(saaSTenantId, r => r.DocumentChatPublicId == documentChatPublicId && r.PublicId == docChatAttachmentPublicId);

            if (tuple is null)
                return null;

            DocumentChatAttachmentDto docChatAttachmentDto = DocumentChatAttachmentMapper.ToDto(tuple);

            return docChatAttachmentDto;
        }
    }
}

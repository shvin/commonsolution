using CS.Base.Enums;
using CS.Base.Interfaces.DocumentAI;
using CS.Base.Interfaces.LegalGENIE;
using CS.Base.Interfaces.Workflow;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.DocumentAI.Workflow
{
    public class DocumentChatAttachmentWorkflowStatusHandler : IWorkflowTargetStatusHandler
    {
        public string Name => "DocumentChatAttachmentWorkflowStatusHandler";
        public string TargetEntityType => "DocumentChatAttachment";

        private readonly IDocumentChatService _doctChatService;
        public DocumentChatAttachmentWorkflowStatusHandler(IDocumentChatService doctChatService)
        {
            _doctChatService = doctChatService;
        }

        public async Task MarkQueuedAsync(string tenantId, string caseDiaryId)
        {
            await _doctChatService.UpdateIndexingStatusAsync(tenantId, caseDiaryId, ExtractionStatus.Queued, "QProcessor", "");
        }

        public async Task MarkWorkflowStartedAsync(string caseDiaryId, string tenantId)
        {
            await _doctChatService.UpdateIndexingStatusAsync(tenantId, caseDiaryId, ExtractionStatus.InProgress, "QProcessor", "");
        }

        public async Task MarkProcessorErrorAsync(string tenantId, string caseDiaryId, string error)
        {
            await _doctChatService.UpdateIndexingStatusAsync(tenantId, caseDiaryId, ExtractionStatus.Failed, "QProcessor", error);
        }

        public async Task MarkWorkflowCompletedAsync(string tenantId, string attachmentId)
        {
            Console.WriteLine($"Updating attachment {attachmentId} to {ExtractionStatus.Complete}");
            await _doctChatService.UpdateIndexingStatusAsync(tenantId, attachmentId, ExtractionStatus.Complete, "QProcessor", "");
        }
    }
}

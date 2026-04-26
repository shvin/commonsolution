using Azure.Messaging.ServiceBus;
using CS.Base.Domain.Case;
using CS.Base.Domain.DocumentAI;
using CS.Base.Domain.Workflow;
using CS.Base.Entities.Workflow;
using CS.Base.Enums;
using CS.Base.Interfaces.DocumentAI;
using CS.Base.Interfaces.Workflow;
using CS.Base.Domain.UserIdentity;
using CS.Base.Interfaces.UserIdentity;
using CS.WebMVC.Shared.UI.Services.DocumentUpload;
using CS.WebMVC.Shared.WebFoundation.Controllers;
using k8s.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;

namespace AdjusterAssist.Controllers
{
    [Route("Document")]
    [Authorize]
    public class DocumentController : AppControllerBase
    {
        private readonly ILogger<DocumentController> _logger;
        private readonly IDocumentChatService _docuChatService;
        private readonly IConfiguration _config;
        private readonly IWebHostEnvironment _env;
        private readonly ITenantContext _tenantContext;
        private readonly ICommonDocumentUploadService _commonDocumentUploadService;
        private readonly IWorkflowAuditService _workflowAuditService;
        private readonly ServiceBusClient _serviceBusClient;
        public DocumentController(
            ILogger<DocumentController> logger
            , IDocumentChatService docuChatService
            , IConfiguration config
            , IWebHostEnvironment env
            , ITenantContext tenantContext
            , IIdentityNormalizer identityNormalizer
            , ICommonDocumentUploadService commonDocumentUploadService
            , IWorkflowAuditService workflowAuditService
            , ServiceBusClient serviceBusClient
        ) : base(identityNormalizer)
        {
            _logger = logger;
            _docuChatService = docuChatService;
            _config = config;
            _env = env;

            _tenantContext = tenantContext;

            _commonDocumentUploadService = commonDocumentUploadService;
            _workflowAuditService = workflowAuditService;
            _serviceBusClient = serviceBusClient;
        }
        
        public async Task<IActionResult> Index()
        {
            var saasTenantId = _tenantContext.GetTenantId();

            List<DocumentChatDto> listDocChatsDto = await _docuChatService.GetDocumentChats(saasTenantId);

            return View(listDocChatsDto);
        }

        [HttpGet("New")]
        public async Task<IActionResult> NewChat()
        {
            var saasTenantId = _tenantContext.GetTenantId();

            string entityPublicId = await _docuChatService.CreateAsync(saasTenantId, CurrentIdentity.Email);

            return RedirectToAction(nameof(Chat), new { entityPublicId });
        }
        
        [HttpGet("{entityPublicId}/drafting", Name = "Drafting")]
        public async Task<IActionResult> Drafting(string entityPublicId)
        {
            ViewBag.DocChatPublicId = entityPublicId;

            var saasTenantId = _tenantContext.GetTenantId();

            List<DocumentChatAttachmentDto> listDocChatAttachments =
                await _docuChatService.GetAttachments(saasTenantId, entityPublicId);

            return View(listDocChatAttachments);
        }

        [HttpGet("{entityPublicId}", Name = "ChatDetails")]
        public async Task<IActionResult> Chat(string entityPublicId)
        {
            ViewBag.DocChatPublicId = entityPublicId;

            var saasTenantId = _tenantContext.GetTenantId();

            List<DocumentChatAttachmentDto> listDocChatAttachments =
                await _docuChatService.GetAttachments(saasTenantId, entityPublicId);

            return View(listDocChatAttachments);
        }

        [HttpGet("{docChatPublicId}/Attachments")]
        public async Task<IActionResult> GetAttachments(string docChatPublicId)
        {
            var saasTenantId = _tenantContext.GetTenantId();
            
            ViewBag.DocChatPublicId = docChatPublicId;

            List<DocumentChatAttachmentDto> listDocChatAttachments = 
                await _docuChatService.GetAttachments(saasTenantId, docChatPublicId);

            return PartialView("_Attachments", model: listDocChatAttachments);
        }

        [HttpGet("CreateUploadSas")]
        public async Task<IActionResult> CreateUploadSas(string fileName, string docChatPublicId)
        {
            string uploadUri = await _commonDocumentUploadService.GenerateUploadSas(fileName, docChatPublicId, "Document", this);

            return Ok(uploadUri);
        }

        [HttpGet("{docChatPublicId}/AttachDocument")]
        public async Task<IActionResult> AttachDocumentAsync(string docChatPublicId, string fileName)
        {
            var saasTenantId = _tenantContext.GetTenantId();

            string docChatAttachmentPublicId =
                await _docuChatService.AttachDocumentToDocChatAsync(saasTenantId, docChatPublicId, CurrentIdentity.Email, fileName);

            string controllerName = ControllerContext.RouteData.Values["controller"]?.ToString();

            var path = $"{saasTenantId}/{controllerName}/{docChatPublicId}/documents";

            WorkflowDefinition wfDef = new WorkflowDefinition
            {
                SaaSTenantId = saasTenantId,
                TrigerredBy = CurrentIdentity.Email,
                Name = "ProcessGenericDocument",
                Description = "Process Any Document",
                TargetEntityType = "DocumentChatAttachment",
                TargetEntityId = docChatAttachmentPublicId,
                ReferenceId = docChatPublicId,
                Type = CS.Base.Enums.WorkflowType.ProcessGenericDocument,
                Steps = new List<WorkflowDefinitionStep>
                {
                    new WorkflowDefinitionStep
                    {
                        Name = "AnalyzeGenericDocument",
                        Description = "AnalyzeGenericDocument",
                        Command = "AnalyzeGenericDocument",
                        Inputs = new Dictionary<string, string>
                        {
                            { "BlobPath", $"{path}" },
                            { "BlobFileName", $"{fileName}" },
                            { "Provider", "azure" }
                        }
                    },
                    new WorkflowDefinitionStep
                    {
                        Name = "PreProcessGenericDocument",
                        Description = "PreProcessGenericDocument",
                        Command = "PreProcessGenericDocument",
                        Inputs = new Dictionary<string, string>
                        {
                            { "BlobPath", $"{path}" },
                            { "BlobFileName", $"{fileName}" },
                            { "Provider", "azure" }
                        }
                    },
                    new WorkflowDefinitionStep
                    {
                        Name = "ExtractGenericDocument",
                        Description = "ExtractGenericDocument",
                        Command = "ExtractGenericDocument",
                        Inputs = new Dictionary<string, string>
                        {
                            { "BlobPath", $"{path}" },
                            { "BlobFileName", $"{fileName}" },
                            { "Provider", "azure" }
                        }
                    },
                    new WorkflowDefinitionStep
                    {
                        Name = "IndexGenericDocument",
                        Description = "IndexGenericDocument",
                        Command = "IndexGenericDocument",
                        Inputs = new Dictionary<string, string>
                        {
                            { "BlobPath", $"{path}" },
                            { "BlobFileName", $"{fileName}" },
                            { "Provider", "azure" }
                        }
                    }/*,
                    new WorkflowDefinitionStep
                    {
                        Name = "UpdateDocumentStatus",
                        Description = "UpdateDocumentStatus",
                        Command = "UpdateDocumentStatus",
                        Inputs = new Dictionary<string, string>
                        {
                            { "DocumentPublicId", $"{docChatPublicId}" }
                        }
                    }*/
                }
            };

            var (rowKey, publicId, steps) =
                await _workflowAuditService.CreateWorkflowAsync(
                wfDef.SaaSTenantId,
                wfDef.TrigerredBy,
                wfDef.ReferenceId,
                wfDef.TargetEntityType,
                wfDef.TargetEntityId,
                WorkflowType.ClassifyDocument,
                wfDef.Description,
                wfDef.Steps.Count,
                JsonConvert.SerializeObject(wfDef));

            _logger.LogInformation("Document Queued: created WorkflowExecution {PublicId} with steps: \n{steps}", publicId, steps);

            var queuePayload = new WorkflowQueueMessage
            {
                WorkflowExecutionPublicId = publicId,
                WorkflowExecutionRowKey = rowKey,
                WorkflowDefinition = wfDef
            };

            string workflowQueueMessage = JsonConvert.SerializeObject(queuePayload);

            // ---- ASYNC EXECUTION ----
            var sender = _serviceBusClient.CreateSender(_config["ServiceBus:QueueName"]);

            //var sbMessage = new ServiceBusMessage(message);
            var sbMessage = new ServiceBusMessage(workflowQueueMessage)
            {
                MessageId = publicId
            };

            await sender.SendMessageAsync(sbMessage);

            //await _legalCaseService.SetDocumentToIndexingAsync(saasTenantId, caseDocPublicId, publicId);

            return Ok();
        }

        [HttpGet("{docChatPublicId}/Attachments/{docChatAttachmentPublicId}/IndexStatus")]
        public async Task<IActionResult> AttachmentIndexStatus(string docChatPublicId, string docChatAttachmentPublicId)
        {
            var saasTenantId = _tenantContext.GetTenantId();

            DocumentChatAttachmentDto docChatAttachmentDto =
                await _docuChatService.GetAttachment(saasTenantId, docChatPublicId, docChatAttachmentPublicId);

            return Json(new
            {
                isComplete = docChatAttachmentDto.IsIndexed,
                status = docChatAttachmentDto.IndexingStatus.ToString(),
                attachmentId = docChatAttachmentDto.PublicId
            });
        }
    }
}

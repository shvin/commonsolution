using Azure.Messaging.ServiceBus;
using CS.Base.Domain.Case;
using CS.Base.Domain.DocumentAI;
using CS.Base.Domain.Http;
using CS.WebMVC.Shared.WebFoundation.Controllers;
using CS.Base.Domain.Workflow;
using CS.Base.Entities.Workflow;
using CS.Base.Enums;
using CS.Base.Exceptions;
using CS.Base.Interfaces.Account;
using CS.Base.Interfaces.LegalGENIE;
using CS.Base.Interfaces.SaaS;
using CS.Base.Interfaces.UserIdentity;
using CS.Base.Interfaces.Workflow;
using CS.Base.Utilities;
using CS.Infra.AzureStorage.Services;
using CS.Infra.OpenAI.Exceptions;
using CS.Infra.Pinecone;
using CS.Infrastructure.Http.Interfaces;
using CS.Services.SaaS.Interfaces;
using CS.Services.Workflow;
using CS.WebMVC.Shared.DocumentUpload;
using DocumentFormat.OpenXml.Spreadsheet;

/*using CS.WebMVC.Shared.Services.ActionFilters;
using CS.WebMVC.Shared.Services.Helpers;*/
/*using CS.WebMVC.Shared.UI.Services.DocumentUpload;
*/using LegalCoPilot.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Graph.Models.IdentityGovernance;
using MyLexPilot.Services;
using Newtonsoft.Json;

namespace LegalCoPilot.Controllers
{
    [Route("cases")]
    /*[RequireBusinessUnit("Legal")]*/
    [Authorize]
    public class LegalAssistantController : AppControllerBase
    {
        private readonly ILogger<LegalAssistantController> _logger;

        private readonly IWebHostEnvironment _env;
        private readonly IConfiguration _config;
        private readonly ITenantContext _tenantContext;
        /*private readonly IUserClaimsAccessor _claimsAccessor;*/
        private readonly IWorkflowAuditService _workflowAuditService;
        private readonly IWorkflowExecutionReader _executionReader;
        private readonly PineconeRagService _pineconeRagService;

        private readonly ServiceBusClient _serviceBusClient;
        private readonly BlobStorageService _blobStorage;

        protected readonly ICSHttpClient _csHttpClient;

        private readonly ILegalCaseService _legalCaseService;
        private readonly ICommonDocumentUploadService _commonDocumentUploadService;
        /*private readonly IUserOnboardingState _userOnboardingState;*/

        private readonly IUserContextService _userContext;
        private readonly IUserOnboardingStrategyResolver _strategyResolver;

        private readonly CaseTemplateService _caseTemplateService;

        /*private readonly IWorkflowOrchestrator _workflowOrchestrator;*/
        public LegalAssistantController(
              IWebHostEnvironment env
            , ICSHttpClient csHttpClient
            , ITenantContext tenantContext
            , IWorkflowAuditService workflowAuditService
            , PineconeRagService pineconeRagService
            /*, IUserClaimsAccessor claimsAccessor*/
            , IIdentityNormalizer identityNormalizer
            , IWorkflowExecutionReader executionReader
            , IConfiguration config
            , ILogger<LegalAssistantController> logger
            , ServiceBusClient serviceBusClient
            , BlobStorageService blobStorage
            , ILegalCaseService legalCaseService
            , ICommonDocumentUploadService commonDocumentUploadService
            /*, IUserOnboardingState userOnboardingState*/
            , IUserContextService userContext
            , IUserOnboardingStrategyResolver strategyResolver
            , CaseTemplateService caseTemplateService
        /*, IWorkflowOrchestrator workflowOrchestrator*/
        ) : base(identityNormalizer)
        {
            _env = env;
            _tenantContext = tenantContext;

            /*_claimsAccessor = claimsAccessor;*/

            _logger = logger;
            _config = config;

            _executionReader = executionReader;

            _csHttpClient = csHttpClient;

            _workflowAuditService = workflowAuditService;

            _pineconeRagService = pineconeRagService;

            _serviceBusClient = serviceBusClient;
            _blobStorage = blobStorage;

            _legalCaseService = legalCaseService;
            _commonDocumentUploadService = commonDocumentUploadService;

            /*_userOnboardingState = userOnboardingState;*/
            _strategyResolver = strategyResolver;

            _caseTemplateService = caseTemplateService;

            /*_workflowOrchestrator = workflowOrchestrator;*/
        }

        [Route("embedding-dimension")]
        [HttpGet]
        public async Task<IActionResult> GetEmbeddingDimension()
        {
            int dim = await _pineconeRagService.ProbeEmbeddingDimensionAsync();
            return Ok(new { dimension = dim });
        }

        [HttpGet("home")]
        public async Task<IActionResult> GuidedHome()
        {
            //var saasTenantId = _tenantContext.GetTenantId();
            string saasTenantId = CurrentIdentity.InternalTenantId;

            var givenName = CurrentIdentity.Name?.Split(' ').FirstOrDefault()
                            ?? CurrentIdentity.Email?.Split('@').FirstOrDefault()
                            ?? "there";

            IEnumerable<LegalCaseDto> allCases;
            try { allCases = await _legalCaseService.GetAllCasesAsync(saasTenantId); }
            catch { allCases = Enumerable.Empty<LegalCaseDto>(); }

            var recentCases = (allCases ?? Enumerable.Empty<LegalCaseDto>())
                .OrderByDescending(c => c.CreatedOn)
                .Take(3)
                .ToList();

            ViewBag.GivenName = givenName;
            ViewBag.RecentCases = recentCases;

            return View("GuidedHome");
        }

        [HttpGet("NewCase")]
        public async Task<IActionResult> NewCase()
        {
            /*var userInfo = _claimsAccessor.GetUserInfo(User);*/

            //var saasTenantId = _tenantContext.GetTenantId();
            string saasTenantId = CurrentIdentity.InternalTenantId;

            return View();
        }

        [HttpGet("Chat")]
        public async Task<IActionResult> Chat()
        {
            /*var userInfo = _claimsAccessor.GetUserInfo(User);*/

            //var saasTenantId = _tenantContext.GetTenantId();
            string saasTenantId = CurrentIdentity.InternalTenantId;

            return View();
        }

        [HttpPost("CreateCase")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateCaseAsync([FromForm] AddCaseRequest caseRequest)
        {
            /*var userInfo = _claimsAccessor.GetUserInfo(User);*/

            //var saasTenantId = _tenantContext.GetTenantId();
            var saasTenantId = CurrentIdentity.InternalTenantId;//_tenantContext.GetTenantId();

            if (!ModelState.IsValid)
            {
                // Optionally re-display the form with validation errors
                return View("NewCase", caseRequest);
            }

            string casePublicId = await _legalCaseService.CreateMaualCaseAsync(saasTenantId, CurrentIdentity.Email/*userInfo.Email*/, caseRequest);

            return RedirectToAction("Index");
        }

        [HttpGet("")]
        public async Task<IActionResult> Index()
        {
            /*var userInfo = _claimsAccessor.GetUserInfo(User);*/
            var strategy = _strategyResolver.Resolve("");

            /*bool exitingUser = await strategy.IsExistingUserAsync(userInfo);

            // If user exists, PostLogin.cshtml is not loaded & hence redirect to app url
            if (!exitingUser)
                return RedirectToAction("PostLogin", "Account");*/

            var saasTenantId = CurrentIdentity.InternalTenantId;//_tenantContext.GetTenantId();

            var cases = await _legalCaseService.GetAllCasesAsync(saasTenantId);
            Console.WriteLine($"{JsonConvert.SerializeObject(cases)}");
            var vm = new CaseViewModel
            {
                Tenant = saasTenantId,
                /*ClaimType = claimType,*/
                Title = "🧠 Claims Assistant",
                ShowFnolUpload = true,
                ShowAIQuestions = true,
                casesList = cases
            };

            return View(viewName: "Index", vm);
        }

        [HttpGet("/List")]
        public async Task<IActionResult> CasesListAsync()
        {
            //var saasTenantId = _tenantContext.GetTenantId();
            var saasTenantId = CurrentIdentity.InternalTenantId;

            var cases = await _legalCaseService.GetAllCasesAsync(saasTenantId);

            Console.WriteLine(JsonConvert.SerializeObject(cases));

            return Json(cases);
        }
        [HttpGet("Document")]
        public async Task<IActionResult> StreamPdf(string casePublicId, string fileName)
        {
            //var saasTenantId = _tenantContext.GetTenantId();
            var saasTenantId = CurrentIdentity.InternalTenantId;

            string controllerName = ControllerContext.RouteData.Values["controller"]?.ToString();

            var path = $"{saasTenantId}/{controllerName}/{casePublicId}/documents";

            var caseDocs = await _legalCaseService.GetAllCaseDocumentsAsync(saasTenantId, casePublicId);
            var caseDoc = caseDocs.FirstOrDefault();

            var stream = await _blobStorage.DownloadFileAsync(path, fileName);
            return File(stream, "application/pdf");
        }

        [HttpGet("{casePublicId}/Insights", Name = "CaseInsights")]
        public async Task<IActionResult> InsightsAsync(string casePublicId)
        {
            //var saasTenantId = _tenantContext.GetTenantId();
            var saasTenantId = CurrentIdentity.InternalTenantId;

            string controllerName = ControllerContext.RouteData.Values["controller"]?.ToString();
            var path = $"{saasTenantId}/{controllerName}/{casePublicId}/documents";

            var stream = await _blobStorage.DownloadFileAsync(path, $"{casePublicId}.caseUIAnalysisResultJson.json");

            if (stream is null)
                return RedirectToRoute("CaseAssistant", new { casePublicId });

            var viewModel = await _caseTemplateService.LoadFromStreamAsync(stream);
            return View("Insights", viewModel);
        }

        // Accept only IDs that start with LCE-
        /*[HttpGet("{casePublicId:regex(^LCE-.+$)}", Name = "CaseDetails")]*/
        [HttpGet("{casePublicId}/Assistant", Name = "CaseAssistant")]
        public async Task<IActionResult> AssistantAsync(string casePublicId)
        {
            //var saasTenantId = _tenantContext.GetTenantId();
            var saasTenantId = CurrentIdentity.InternalTenantId;

            var existingCase =
                await _legalCaseService.GetCaseSummaryAsync(saasTenantId, casePublicId);

            ViewData["PageContext"] = "Dashboard"; // cross-case chat
            ViewData["CasePublicId"] = casePublicId;

            return View(viewName: "CaseWorkspace", model: existingCase);
        }

        [HttpDelete("{casePublicId}/Delete")]
        public async Task<IActionResult> DeleteCaseAsync(string casePublicId)
        {
            //var saasTenantId = _tenantContext.GetTenantId();
            var saasTenantId = CurrentIdentity.InternalTenantId;

            bool status = await _legalCaseService.DeleteCaseAsync(saasTenantId, casePublicId);

            return Ok(new { success = status });
        }

        [HttpPost("{casePublicId}/AttachDocument")]
        public async Task<IActionResult> AttachDocumentAsync(List<IFormFile> files, string casePublicId)
        {
            //var saasTenantId = _tenantContext.GetTenantId();
            var saasTenantId = CurrentIdentity.InternalTenantId;

            /*var userInfo = _claimsAccessor.GetUserInfo(User);*/

            await _commonDocumentUploadService.AttachDocumentAsync(
                saasTenantId, files, casePublicId, "Case", this);

            string caseDocPublicId = 
                await _legalCaseService.AttachDocumentToCaseAsync(
                    saasTenantId, casePublicId, CurrentIdentity.Email, files[0].FileName);

            string controllerName = ControllerContext.RouteData.Values["controller"]?.ToString();

            var path = $"{saasTenantId}/{controllerName}/{casePublicId}/documents";
            var fileName = files[0].FileName;

            // Create SAS URL
            var sasUrl = await _blobStorage.GetPublicFileUrlAsync(path, fileName, TimeSpan.FromMinutes(30));

            if (sasUrl == null)
                throw new Exception($"Failed to generate SAS for {fileName}");

            bool ready = await WaitForBlobReadableAsync(sasUrl);
            if (!ready)
                throw new Exception($"Blob not readable yet for {fileName}");

            WorkflowDefinition wfDef = new WorkflowDefinition
            {
                SaaSTenantId = saasTenantId,
                TrigerredBy = CurrentIdentity.Email,
                Name = "ProcessCaseDocument",
                Description = "Process Case Document",
                TargetEntityType = "LegalCase",
                TargetEntityId = casePublicId,
                ReferenceId = Guid.NewGuid().ToString(),
                Type = CS.Base.Enums.WorkflowType.ProcessDocument,
                Steps = new List<WorkflowDefinitionStep>
                {
                    new WorkflowDefinitionStep
                    {
                        Name = "DocumentAnalysis",
                        Description = "DocumentAnalysis",
                        Command = "DocumentAnalysis",
                        Inputs = new Dictionary<string, string>
                        {
                            { "BlobPath", $"{path}" },
                            { "BlobFileName", $"{fileName}" },
                            { "Provider", "azure" },
                            { "CaseDocumentPublicId", $"{caseDocPublicId}" }
                        }
                    },
                    new WorkflowDefinitionStep
                    {
                        Name = "DocumentPreProcessing",
                        Description = "DocumentPreProcessing",
                        Command = "DocumentPreProcessing",
                        Inputs = new Dictionary<string, string>
                        {
                            { "BlobPath", $"{path}" },
                            { "BlobFileName", $"{fileName}" },
                            { "Provider", "azure" }
                        }
                    },
                    new WorkflowDefinitionStep
                    {
                        Name = "DocumentExtraction",
                        Description = "DocumentExtraction",
                        Command = "DocumentExtraction",
                        Inputs = new Dictionary<string, string>
                        {
                            { "BlobPath", $"{path}" },
                            { "BlobFileName", $"{fileName}" },
                            { "Provider", "azure" }
                        }
                    },
                    new WorkflowDefinitionStep
                    {
                        Name = "DocumentIndexing",
                        Description = "DocumentIndexing",
                        Command = "DocumentIndexing",
                        Inputs = new Dictionary<string, string>
                        {
                            { "BlobPath", $"{path}" },
                            { "BlobFileName", $"{fileName}" },
                            { "Provider", "azure" }
                        }
                    },
                    new WorkflowDefinitionStep
                    {
                        Name = "UpdateDocumentStatus",
                        Description = "UpdateDocumentStatus",
                        Command = "UpdateDocumentStatus",
                        Inputs = new Dictionary<string, string>
                        {
                            { "DocumentPublicId", $"{caseDocPublicId}" }
                        }
                    }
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
            
            await _legalCaseService.SetDocumentToIndexingAsync(saasTenantId, caseDocPublicId, publicId);

            return Ok();
        }

        [HttpGet("{casePublicId}/Attachments")]
        public async Task<IActionResult> GetAttachments(string casePublicId)
        {
            /*var userInfo = _claimsAccessor.GetUserInfo(User);*/

            var attachments = new List<LegalCaseAttachmentDto>();

            ViewBag.casePublicId = casePublicId;

            //var saasTenantId = _tenantContext.GetTenantId();
            var saasTenantId = CurrentIdentity.InternalTenantId;

            try
            {
                attachments =
                    (List<LegalCaseAttachmentDto>)await _legalCaseService.GetAllCaseDocumentsAsync(
                        saasTenantId, casePublicId);

                return PartialView("_AttachmentList", model: attachments);
            }
            catch (Exception ex)
            {
                return PartialView("_AttachmentList", model: null);
            }
        }        

        [HttpGet("{casePublicId}/DiaryEntries")]
        public async Task<IActionResult> DiaryEntriesAsync(string casePublicId)
        {
            //var saasTenantId = _tenantContext.GetTenantId();
            var saasTenantId = CurrentIdentity.InternalTenantId;

            var caseDiaryEntries = await _legalCaseService.GetAllCaseDiaryEntriesAsync(saasTenantId, casePublicId);

            var result = caseDiaryEntries.Select(e => new
            {
                rowKey = e.RowKey,
                publicId = e.PublicId,
                addedBy = e.CreatedBy,
                createdAt = e.CreatedOn,
                content = e.Content,
                aiSummary = e.AISummary,
                isProcessing = e.IsProcessing,
                title = e.Title,
                source = "LLM"
            });
            ViewBag.CasePublicId = casePublicId;
            return Json(result);
        }

        [HttpGet("{casePublicId}/Diary", Name = "CaseDiary")]
        public async Task<IActionResult> DiaryAsync(string casePublicId)
        {
            //var saasTenantId = _tenantContext.GetTenantId();
            var saasTenantId = CurrentIdentity.InternalTenantId;

            var caseDiaryEntries = await _legalCaseService.GetAllCaseDiaryEntriesAsync(saasTenantId, casePublicId);

            ViewBag.casePublicId = casePublicId;

            return View("CaseDiary", model: caseDiaryEntries);
        }
        
        [HttpGet("{casePublicId}/Diary/List")]
        public async Task<IActionResult> DiaryListAsync(string casePublicId)
        {
            //var saasTenantId = _tenantContext.GetTenantId();
            var saasTenantId = CurrentIdentity.InternalTenantId;

            var entries = await _legalCaseService
                .GetAllCaseDiaryEntriesAsync(saasTenantId, casePublicId);

            return Json(entries);
        }

        [HttpPost("{casePublicId}/AddDiaryEntry")]
        public async Task<IActionResult> AddDiaryEntry([FromBody] AddDiaryEntryRequest content, string casePublicId)
        {
            /*var userInfo = _claimsAccessor.GetUserInfo(User);*/
            //var saasTenantId = _tenantContext.GetTenantId();
            var saasTenantId = CurrentIdentity.InternalTenantId;

            (string diaryEntryRowKey, string diaryEntryPublicId) = 
                await _legalCaseService.AddDiaryEntryToCaseAsync(
                    saasTenantId, casePublicId, CurrentIdentity.Email, content.Content);

            WorkflowDefinition wfDef = new WorkflowDefinition
            {
                SaaSTenantId = saasTenantId,
                TrigerredBy = CurrentIdentity.Email,
                Name = "ProcessCaseDiaryEntry",
                Description = "Process Case Diary Entry",
                TargetEntityType = "LegalCaseDiaryEntry",
                TargetEntityId = diaryEntryPublicId,
                ReferenceId = Guid.NewGuid().ToString(),
                Type = CS.Base.Enums.WorkflowType.ProcessCaseDiaryEntry,
                Steps = new List<WorkflowDefinitionStep>
                    {
                        /*new WorkflowDefinitionStep
                        {
                            Name = "IndexDiaryEntry",
                            Description = "IndexDiaryEntry",
                            Command = "IndexDiaryEntry",
                            Inputs = new Dictionary<string, string>
                            {
                                { "CasePublicId", $"{casePublicId}" },
                                { "Content", $"{content.Content}" },
                                { "DiaryEntryRowKey", $"{diaryEntryRowKey}" },
                                { "DiaryEntryPublicId", $"{diaryEntryPublicId}" }
                            }
                        },*/
                        new WorkflowDefinitionStep
                        {
                            Name = "SummarizeDiaryEntry",
                            Description = "SummarizeDiaryEntry",
                            Command = "SummarizeDiaryEntry",
                            Inputs = new Dictionary<string, string>
                            {
                                { "Content", $"{content.Content}" },
                                { "DiaryEntryRowKey", $"{diaryEntryRowKey}" },
                                { "DiaryEntryPublicId", $"{diaryEntryPublicId}" }
                            }
                        }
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

            _logger.LogInformation("MVC Workflow: created WorkflowExecution {PublicId} with steps: \n{steps}", publicId, steps);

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

            return Ok();
        }

        [HttpPost("{casePublicId}/SaveDiaryEntry")]
        public async Task<IActionResult> SaveDiaryEntryAsync([FromBody] DiaryEntryModel model)
        {
            //var saasTenantId = _tenantContext.GetTenantId();
            var saasTenantId = CurrentIdentity.InternalTenantId;

            var updatedContent = model.Content;

            await _legalCaseService.UpdateDiaryEntryToCaseAsync(saasTenantId, model.RowKey, updatedContent);

            return Ok(new { content = updatedContent });
        }

        [HttpGet("Upload")]
        public IActionResult Upload()
        {
            var draftPublicId = PublicIdGenerator.GenerateWithTimestamp("DRF");

            ViewBag.DraftPublicId = draftPublicId;
            return View("New");
        }

        [HttpPost("Upload")]
        public async Task<IActionResult> Upload(IFormFile file, CancellationToken ct)
        {
            //await _saaSPlanService.SeedTemplatePlans();
            try
            {
                //var saasTenantId = _tenantContext.GetTenantId();
                var saasTenantId = CurrentIdentity.InternalTenantId;

                /*var userInfo = _claimsAccessor.GetUserInfo(User);*/

                /*int timesUsage =
                   await _featureUsageService.GetUsageCountAsync(
                       saasTenantId, "LegalAssist", userInfo.Email);*/

                /*if (timesUsage > 3)
                {
                    // Reject request (429 or 403)
                    *//*context.Response.StatusCode = 429;
                    await context.Response.WriteAsync("Daily usage limit reached.");*//*
                    return BadRequest(new { error = "Usage limit reached." });
                }*/

                if (file == null || file.Length == 0)
                    return BadRequest(new { error = "No file uploaded" });

                (string casePublicId, string documentPublicId) =
                    await _legalCaseService.CreateCaseWithDocumentAsync(
                        saasTenantId,
                        CurrentIdentity.Email, file.FileName);

                string controllerName = ControllerContext.RouteData.Values["controller"]?.ToString();

                var path = $"{saasTenantId}/{controllerName}/{casePublicId}/documents";
                var fileName = file.FileName;

                using var stream = file.OpenReadStream();
                await _blobStorage.UploadFileAsync(path, fileName, stream);

                // Create SAS URL
                var sasUrl = await _blobStorage.GetPublicFileUrlAsync(
                    path, fileName, TimeSpan.FromMinutes(30));

                if (sasUrl == null)
                    throw new Exception($"Failed to generate SAS for {fileName}");

                //Console.WriteLine($"[BATCH {batchIndex}] Verifying blob readiness...");

                bool ready = await WaitForBlobReadableAsync(sasUrl);
                if (!ready)
                    throw new Exception($"Blob not readable yet for {fileName}");

                WorkflowDefinition wfDef = new WorkflowDefinition
                {
                    SaaSTenantId = saasTenantId,
                    TrigerredBy = CurrentIdentity.Email,
                    Name = "ProcessDocument",
                    Description = "Process Document",
                    TargetEntityType = "LegalCase",
                    TargetEntityId = casePublicId,
                    ReferenceId = Guid.NewGuid().ToString(),
                    Type = WorkflowType.CreateCaseFromDocument,
                    Steps = new List<WorkflowDefinitionStep>
                    {
                        new WorkflowDefinitionStep
                        {
                            Name = "DocumentAnalysis",
                            Description = "DocumentAnalysis",
                            Command = "DocumentAnalysis",
                            Inputs = new Dictionary<string, string>
                            {
                                { "BlobPath", $"{path}" },
                                { "BlobFileName", $"{fileName}" },
                                { "Provider", "azure" }
                            }
                        },
                        /*new WorkflowDefinitionStep
                        {
                            Name = "DocumentPreProcessing",
                            Description = "DocumentPreProcessing",
                            Command = "DocumentPreProcessing",
                            Inputs = new Dictionary<string, string>
                            {
                                { "DocumentPublicId", $"{documentPublicId}" },
                                { "BlobPath", $"{path}" },
                                { "BlobFileName", $"{fileName}" },
                                { "Provider", "azure" }
                            }
                        },*/
                        new WorkflowDefinitionStep
                        {
                            Name = "DocumentExtraction",
                            Description = "DocumentExtraction",
                            Command = "DocumentExtraction",
                            Inputs = new Dictionary<string, string>
                            {
                                { "BlobPath", $"{path}" },
                                { "BlobFileName", $"{fileName}" },
                                { "Provider", "azure" }
                            }
                        },
                        new WorkflowDefinitionStep
                        {
                            Name = "DocumentIndexing",
                            Description = "DocumentIndexing",
                            Command = "DocumentIndexing",
                            Inputs = new Dictionary<string, string>
                            {
                                { "BlobPath", $"{path}" },
                                { "BlobFileName", $"{fileName}" },
                                { "Provider", "azure" }
                            }
                        },
                        new WorkflowDefinitionStep
                        {
                            Name = "CreateCase",
                            Description = "CreateCase",
                            Command = "CreateCaseFromTextCommand",
                            Inputs = new Dictionary<string, string>
                            {
                                { "BlobPath", $"{path}" },
                                { "BlobFileName", $"{fileName}" },
                                { "Provider", "azure" }
                            }
                        },
                        new WorkflowDefinitionStep
                        {
                            Name = "ClassifyDocument",
                            Description = "ClassifyDocument",
                            Command = "OpenAIClassificationCommand"
                        }
                        ,
                        new WorkflowDefinitionStep
                        {
                            Name = "AnalyzeCase",
                            Description = "AnalyzeCase",
                            Command = "CaseAnalysis"
                        }
                    }
                };

                /*var sender = _serviceBusClient.CreateSender(_config["ServiceBus:QueueName"]);
                string message = JsonConvert.SerializeObject(wfDef);
                var sbMessage = new ServiceBusMessage(message);
                await sender.SendMessageAsync(sbMessage);*/

                var (rowKey, publicId, steps) =
                await _workflowAuditService.CreateWorkflowAsync(
                    wfDef.SaaSTenantId,
                    wfDef.TrigerredBy,
                    wfDef.ReferenceId,
                    wfDef.TargetEntityType,
                    wfDef.TargetEntityId,
                    wfDef.Type,
                    wfDef.Description,
                    wfDef.Steps.Count,
                    JsonConvert.SerializeObject(wfDef));

                _logger.LogInformation("MVC Workflow: created WorkflowExecution {PublicId} with steps: \n{steps}", publicId, steps);

                //await _legalCaseService.SetWorkflowIdAsync(saasTenantId, casePublicId, publicId, "system");

                //await _workflowOrchestrator.ExecuteAsync(saasTenantId, publicId, WorkflowTriggerSource.Mvc, ct);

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

                var model = await _executionReader.GetExecutionDetailsAsync(wfDef.SaaSTenantId, publicId);

                return Ok(new
                {
                    success = true,
                    casePublicId = casePublicId,
                    workflowId = publicId,
                    log = model
                });
            }
            catch (StorageException ex)
            {
                _logger.LogError(ex, $"Upload failed with error: {ex.Message}");
                TempData["Error"] = "Upload failed: " + ex.Message;
                return BadRequest(ex.Message);
            }
        }        
        
        [HttpGet("{casePublicId}/casesetupagent/{workflowId}")]
        public async Task<IActionResult> CaseSetupAgent(string casePublicId, string workflowId)
        {
            /*var userInfo = _claimsAccessor.GetUserInfo(User);*/

            //var saasTenantId = _tenantContext.GetTenantId();
            var saasTenantId = CurrentIdentity.InternalTenantId;

            ViewBag.casePublicId = casePublicId;
            ViewBag.workflowId = workflowId;

            return View("casesetup-agent-new");
        }

        [HttpGet("{casePublicId}/casesetupagent/{workflowId}/status")]
        public async Task<IActionResult> CaseSetupAgentStatus(string casePublicId, string workflowId)
        {
            /*var userInfo = _claimsAccessor.GetUserInfo(User);*/

            //var saasTenantId = _tenantContext.GetTenantId();
            var saasTenantId = CurrentIdentity.InternalTenantId;

            ViewBag.casePublicId = casePublicId;
            ViewBag.workflowId = workflowId;

            var model = await _executionReader.GetExecutionDetailsAsync(saasTenantId, workflowId);

            return Ok(model);
        }

        [HttpGet("{casePublicId}/casesetup-agent")]
        public async Task<IActionResult> CaseSetupAgent(string casePublicId)
        {
            /*var userInfo = _claimsAccessor.GetUserInfo(User);*/

            //var saasTenantId = _tenantContext.GetTenantId();


            ViewBag.casePublicId = casePublicId;

            return View("casesetup-agent");
        }

        [HttpGet("{casePublicId}/casesetup-status")]
        public async Task<IActionResult> CaseSetupStatus(string casePublicId)
        {
            /*var userInfo = _claimsAccessor.GetUserInfo(User);*/

            //var saasTenantId = _tenantContext.GetTenantId();
            var saasTenantId = CurrentIdentity.InternalTenantId;

            var existingCase =
                await _legalCaseService.GetCaseSummaryAsync(saasTenantId, casePublicId);

            
            ViewBag.casePublicId = casePublicId;

            return Ok(new { existingCase.CaseLifecycleStatus });
        }        
        private async Task<bool> WaitForBlobReadableAsync(string sasUrl, int maxRetries = 10)
        {
            using var httpClient = new HttpClient();

            for (int i = 0; i < maxRetries; i++)
            {
                try
                {
                    var res = await httpClient.GetAsync(sasUrl);
                    if (res.IsSuccessStatusCode)
                        return true;
                }
                catch { }

                await Task.Delay(200); // wait 200ms before retry
            }

            return false;
        }
        
        [HttpGet("{saaSTenantId}/{workflowExecutionPublicId}/claimsetup")]        
        public async Task<IActionResult> GetWorkflowSteps(
            [FromRoute] string workflowExecutionPublicId, [FromRoute] string saaSTenantId)
        {
            var model = await _executionReader.GetExecutionDetailsAsync(saaSTenantId, workflowExecutionPublicId);

            return Ok(model);

            if (string.IsNullOrWhiteSpace(workflowExecutionPublicId))
                return BadRequest("workflowExecutionId is required.");

            if (string.IsNullOrWhiteSpace(saaSTenantId))
                return BadRequest("saaSTenantId is required.");

            var steps = await _workflowAuditService
                .GetWorkflowSteps(saaSTenantId, workflowExecutionPublicId);

            if (steps == null || !steps.Any())
                return NotFound(new
                {
                    Message = "No workflow steps found.",
                    WorkflowExecutionId = workflowExecutionPublicId,
                    SaaSTenantId = saaSTenantId
                });

            // Order steps by StepOrder for UI
            var ordered = steps.OrderBy(s => s.StepOrder);

            return Ok(new
            {
                WorkflowExecutionId = workflowExecutionPublicId,
                SaaSTenantId = saaSTenantId,
                StepCount = ordered.Count(),
                Steps = ordered
            });
        }

        [HttpGet("NewDraft")]
        public async Task<IActionResult> NewDraft()
        {
            /*var userInfo = _claimsAccessor.GetUserInfo(User);*/
            //var saasTenantId = _tenantContext.GetTenantId();
            var saasTenantId = CurrentIdentity.InternalTenantId;

            var draftPublicId = PublicIdGenerator.GenerateWithTimestamp("DFT");

            return RedirectToAction(nameof(Draft), new { draftPublicId });
        }

        [HttpGet("{draftPublicId}", Name = "Draft")]
        public async Task<IActionResult> Draft(string draftPublicId)
        {
            /*var userInfo = _claimsAccessor.GetUserInfo(User);*/
            //var saasTenantId = _tenantContext.GetTenantId();
            var saasTenantId = CurrentIdentity.InternalTenantId;

            ViewBag.DraftPublicId = draftPublicId;

            return View(viewName: "Drafting");
        }
    }
}

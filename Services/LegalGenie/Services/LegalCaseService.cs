using CS.Infra.OpenAI.Models;
using CS.Infrastructure.AzureTableStorage.Entities;
using CS.Infrastructure.AzureTableStorage.Interfaces;
using CS.Infrastructure.AzureTableStorage.Helpers;
using CS.Services.LegalGenie.Entities;
using CS.Services.LegalGenie.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CS.Base.Domain.Case;
/*using CS.Infra.AzureAISearch.Client;*/
using CS.Infra.Pinecone;
using CS.Services.Workflow;
using System.Text.Json;
using Azure.AI.OpenAI;
using CS.Services.LegalGenie.Utilities;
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

namespace CS.Services.LegalGenie.Services
{
    public class LegalCaseService : ILegalCaseService
    {
        private readonly IEntityService<LegalCaseDocumentEntity> _workflowService;
        
        private readonly IEntityService<LegalCaseEntity> _caseService;
        private readonly IEntityService<LegalCaseExtractionEntity> _caseExtractionService;
        private readonly IEntityService<LegalCaseDocumentEntity> _documentService;
        private readonly IEntityService<LegalCaseDiaryEntity> _caseDiaryService;
        /*private readonly AzureSearchIndexBuilder _azureSearchIndexBuilder;*/
        private readonly IWorkflowAuditService _workflowAuditService;
        private readonly ILogger<LegalCaseService> _logger;
        private readonly CasePromotionService _casePromotionService;
        private readonly IWorkflowNextStepService _workflowNextStepService;
        public LegalCaseService(
            IEntityService<LegalCaseDocumentEntity> documentService,
            IEntityService<LegalCaseEntity> caseService,
            IEntityService<LegalCaseExtractionEntity> caseExtractionService,
            IEntityService<LegalCaseDiaryEntity> caseDiaryService,
            IEntityService<LegalCaseDocumentEntity> workflowService
            , IWorkflowAuditService workflowAuditService
            /*, AzureSearchIndexBuilder azureSearchIndexBuilder*/
            , IWorkflowNextStepService workflowNextStepService
            , CasePromotionService casePromotionService
            , ILogger<LegalCaseService> logger)
        {
            _workflowService = workflowService;
            _workflowAuditService = workflowAuditService;
            _caseDiaryService = caseDiaryService;
            _documentService = documentService;
            _caseService = caseService;
            _caseExtractionService = caseExtractionService;
            /*_azureSearchIndexBuilder = azureSearchIndexBuilder;*/
            _workflowNextStepService = workflowNextStepService;
            _casePromotionService = casePromotionService;
            _logger = logger;
        }
        public async Task<(string diaryEntryRowKey, string diaryEntryPublicId)> AddDiaryEntryToCaseAsync(string saaSTenantId, string casePublicId, string createdBy, string diaryEntryContent)
        {
            var newCaseDiaryEntry = LegalCaseDiaryEntity.CreateNew(saaSTenantId, casePublicId, createdBy);
            newCaseDiaryEntry.Content = diaryEntryContent;

            await _caseDiaryService.UpsertAsync(newCaseDiaryEntry);

            string caseNumber = string.Empty;

            var existingCases = await _caseService.QueryAsync(
               saaSTenantId,
               log => log.PublicId == casePublicId);

            var existingCase = existingCases.FirstOrDefault();
            if (existingCase is not null)
                caseNumber = existingCase.CaseNumber;

            /*await _azureSearchIndexBuilder.UploadDocumentsAsync("legalcasediary", new[]
            {
                new
                {
                    entryId = newCaseDiaryEntry.RowKey,
                    tenantId = saaSTenantId,
                    legalCaseId = newCaseDiaryEntry.LegalCasePublicId,
                    caseNumber = caseNumber,
                    createdOn = newCaseDiaryEntry.CreatedOn,
                    updatedOn = newCaseDiaryEntry.UpdatedOn,
                    content = newCaseDiaryEntry.Content
                }
            });*/

            return (newCaseDiaryEntry.RowKey, newCaseDiaryEntry.PublicId);
        }
        public async Task UpdateDiaryEntryToCaseAsync(string saaSTenantId, string caseDiaryRowKey, string updatedDiaryEntryContent)
        {
            var existingEntry = await _caseDiaryService.GetAsync(saaSTenantId, caseDiaryRowKey);
            existingEntry.Content = updatedDiaryEntryContent;

            await _caseDiaryService.UpsertAsync(existingEntry);

        }
        public async Task UpdateDiaryEntrySummaryAsync(
            string saaSTenantId, string caseDiaryRowKey,
            DiaryEntryAISummaryDTO deAISummaryDTO)
        {
            var existingEntry = await _caseDiaryService.GetAsync(saaSTenantId, caseDiaryRowKey);

            existingEntry.Title = deAISummaryDTO.EntryTitle;
            existingEntry.AISummary = deAISummaryDTO.OneLineSummary;
            existingEntry.Category = deAISummaryDTO.Category;
            existingEntry.IsUrgent = deAISummaryDTO.IsUrgent;
            existingEntry.NextActionDate = deAISummaryDTO.NextActionDate;
            existingEntry.IsProcessing = false;

            existingEntry.ProceduralStage = deAISummaryDTO.AIInsights.ProceduralStage;
            existingEntry.KeyLegalImplication = deAISummaryDTO.AIInsights.KeyLegalImplication;
            existingEntry.RiskLevel = deAISummaryDTO.AIInsights.RiskLevel;

            existingEntry.RecommendedActionsJson =
                JsonSerializer.Serialize(deAISummaryDTO.AIInsights.RecommendedActions);

            existingEntry.DeadlineOrNextDate = deAISummaryDTO.AIInsights.DeadlineOrNextDate;
            existingEntry.ConfidenceLevel = deAISummaryDTO.AIInsights.ConfidenceLevel;

            await _caseDiaryService.UpsertAsync(existingEntry);

        }
        public async Task<string> CreateMaualCaseAsync(
            string saaSTenantId, string createdBy, AddCaseRequest caseForm)
        {
            // 1️ Create case

            var newCase = LegalCaseEntity.CreateNew(saaSTenantId, createdBy);
            newCase.Source = CaseSource.Manual;
            newCase.CaseLifecycleStatus = CaseLifecycleStatus.Active;
            newCase.CaseSetupWorkflowStatus = CaseSetupWorkflowStatus.Success;
            newCase.CaseNumber = caseForm.CaseNumber;
            newCase.CaseTitle = caseForm.CaseTitle;
            newCase.CaseCategory = caseForm.CaseType;
            newCase.CourtName = caseForm.CourtName;
            /*newCase.JudgeName = caseForm.JudgeName;*/

            await _caseService.UpsertAsync(newCase);

            _logger.LogInformation($"✔ New case {newCase.RowKey} created for tenant {saaSTenantId}");

            return newCase.PublicId;
        }
        public async Task<(string casePublicId, string documentPublicId)> CreateCaseWithDocumentAsync(
            string saaSTenantId, string uploadedBy, string documentName)
        {
            // 1️ Create case

            var newCase = LegalCaseEntity.CreateNew(saaSTenantId, uploadedBy);
            newCase.Source = CaseSource.Document;
            newCase.CaseLifecycleStatus = CaseLifecycleStatus.Draft;
            newCase.CaseSetupWorkflowStatus = CaseSetupWorkflowStatus.Queued;
            newCase.SourceDocument = documentName;

            await _caseService.UpsertAsync(newCase);

            _logger.LogInformation($"✔ New case {newCase.RowKey} created for tenant {saaSTenantId}");

            // 2️ Link document to case
            var newCaseDocument = LegalCaseDocumentEntity.CreateNew(saaSTenantId, newCase.PublicId, uploadedBy);
            newCaseDocument.FileName = documentName;
            //newCaseDocument.SetKeys(saaSTenantId, BaseTableEntity.GenerateRowKey("LCD"));

            await _documentService.UpsertAsync(newCaseDocument);

            return (newCase.PublicId, newCaseDocument.PublicId);

            _logger.LogInformation($"Document {newCaseDocument.RowKey} attached to case {newCase.RowKey}");
        }
        public async Task ProcessAndStoreLegalCaseAsync(
            string saaSTenantId, string casePublicId, string updatedBy, AIExtractedCase aiExCase, ExtractedCase newCase)
        {
            // Step 1: Retrieve the existing case (✅ Using tenant-aware query)

            var existingCases = await _caseService.QueryAsync(
                saaSTenantId,
                log => log.PublicId == casePublicId
            );

            var existingCase = existingCases.FirstOrDefault();
            if (existingCase == null)
                throw new InvalidOperationException($"Case not found with PublicId = {casePublicId}");

            // Step 2: Modify the case

            EntityMapperHelper.MapExtractionToEntity(newCase, existingCase, _logger);
            existingCase.CaseLifecycleStatus = CaseLifecycleStatus.Active; // AI extraction done, data available
            existingCase.CaseSetupWorkflowStatus = CaseSetupWorkflowStatus.Success;

            // 1️ Create case

            var newExCase = LegalCaseExtractionEntity.CreateNew(saaSTenantId, "system");

            newExCase.CasePublicId = existingCase.PublicId;
            var extractionRunId = Guid.NewGuid().ToString("N");
            newExCase.ExtractionRunId = extractionRunId;
            newExCase.ExtractedCase = aiExCase;
            newExCase.RawJson = JsonConvert.SerializeObject(aiExCase);
            // 🔹 Promote meta for querying
            newExCase.ExtractionStatus = aiExCase.ExtractionMeta.ExtractionStatus.Value ?? "Unknown";
            newExCase.ConfidenceScore = aiExCase.ExtractionMeta.ConfidenceScore;
            newExCase.RecommendedAction = aiExCase.ExtractionMeta.RecommendedAction.Value ?? "None";

            await _caseExtractionService.UpsertAsync(newExCase);

            // Step 3: Upsert the modified entity

            var promotionResult = _casePromotionService.Promote(aiExCase, existingCase);
            ApplyPromotionOutcome(existingCase, promotionResult, aiExCase);

            await _caseService.UpsertAsync(existingCase);
        }
        
        public async Task<bool> DeleteCaseAsync(string saaSTenantId, string casePublicId)
        {
            try
            {
                var existingCase = await _caseService.QuerySingleAsync(saaSTenantId, log => log.PublicId == casePublicId);
                await _caseService.DeleteAsync(saaSTenantId, existingCase.RowKey);

                return true;
            }
            catch(Exception ex)
            {
                return false;
            }
        }
        public async Task<LegalCaseDto> GetCaseSummaryAsync(
            string saaSTenantId, string casePublicId)
        {
            // Step 1: Retrieve the existing log entry (✅ Use tenant-aware query)

            /*var existingCases = await _caseService.QueryAsync(
                saaSTenantId,
                log => log.PublicId == casePublicId
            );*/

            var existingCase = await _caseService.QuerySingleAsync(
                saaSTenantId,
                log => log.PublicId == casePublicId
            );

            /*var existingCase = existingCases.FirstOrDefault();*/
            if (existingCase == null)
                throw new InvalidOperationException($"Case not found with PublicId = {casePublicId}");

            // Step 2: Create CaseDTO

            var legalCaseDto = new LegalCaseDto
            {
                PublicId = existingCase.PublicId,
                CaseTitle = existingCase.CaseTitle,
                CaseNumber = existingCase.CaseNumber,
                /*, CourtName = existingCase.CourtName,
                JudgeName = existingCase.JudgeName,
                Status = existingCase.Status,
                FilingDate = existingCase.FilingDate,
                JudgmentDate = existingCase.JudgmentDate,
                DecretalAmount = existingCase.DecretalAmount,
                InterestRate = existingCase.InterestRate,
                CostsAwarded = existingCase.CostsAwarded*/
            };

            var caseAttachments = await _documentService.QueryAsync(
                saaSTenantId,
                log => log.LegalCasePublicId == casePublicId
            );
            if (caseAttachments is not null)
            {
                foreach (LegalCaseDocumentEntity attachment in caseAttachments)
                {
                    LegalCaseAttachmentDto a = new LegalCaseAttachmentDto();
                    a.FileName = attachment.FileName;
                    a.UploadedOn = attachment.CreatedOn;
                    a.IsIndexed = attachment.IsIndexed;
                    a.WorkflowExecutionPublicId = attachment.WorkflowExecutionPublicId;
                    legalCaseDto.Attachments.Add(a);
                }

            }

            //EntityMapperHelper.MapExtractionToEntity(legalCaseDto, existingCase, _logger);

            return legalCaseDto;
        }
        public async Task InvalidateCaseAsync(
            string saaSTenantId, string casePublicId, string updatedBy)
        {
            // Step 1: Retrieve the existing case (✅ Using tenant-aware query)

            var existingCases = await _caseService.QueryAsync(
                saaSTenantId,
                log => log.PublicId == casePublicId
            );

            var existingCase = existingCases.FirstOrDefault();
            if (existingCase == null)
                throw new InvalidOperationException($"Case not found with PublicId = {casePublicId}");

            // Step 2: Modify the case

            //existingCase.Status = CaseStatus;
            existingCase.CaseNumber = "";

            // Step 3: Upsert the modified entity

            await _caseService.UpsertAsync(existingCase);
        }        
        public async Task<IEnumerable<LegalCaseDto>> GetAllCasesAsync(string saaSTenantId)
        {
            var tenantCases = await _caseService.GetAllAsync(saaSTenantId);
            tenantCases = tenantCases.OrderByDescending(g => g.CreatedOn);
            
            var caseSetupWkfExecutions = 
                await _workflowAuditService.GetActiveWorkflows(
                    saaSTenantId,"LegalCase", WorkflowType.CreateCaseFromDocument);

            var latestcaseSetupWkfExecutions = 
                caseSetupWkfExecutions
                .GroupBy(w => w.TargetEntityId)
                .Select(g => g.OrderByDescending(w => w.CreatedOn).First())
                .ToDictionary(w => w.TargetEntityId);
            
            var result = tenantCases.Select(c =>
            {
                latestcaseSetupWkfExecutions.TryGetValue(c.PublicId, out var wf);
                
                var workflowSummary = wf == null
                    ? null
                    : new CaseWorkflowSummaryDto
                    {
                        WorkflowPublicId = wf.PublicId,
                        WorkflowType = wf.Type,
                        IsProcessed = wf.IsProcessed,
                        IsSuccessful = wf.IsSuccessful,
                        TotalSteps = wf.TotalSteps,
                        CompletedSteps = wf.CompletedStepCount,
                        LastSuccessfulStepName = wf.LastSuccessfulStepName,
                        Outcome = wf.Outcome,
                        OutcomeLabel = EnumExtensions.GetDescription<WorkflowExecutionOutcome>((int)wf.Outcome)
                    };
                
                //CaseSetupWorkflowStatus CaseSetupWorkflowStatus = DeriveCaseSetupWorkflowStatus(c, wf);
                //CaseLifecycleStatus caseLifecycleStatus = DeriveCaseLifecycleStatus(c);
                CaseUIStatus caseUIStatus = DeriveCaseGUIStatus(c, wf);

                IReadOnlyList<WorkflowNextStepGroup> nextStepGroups = Array.Empty<WorkflowNextStepGroup>();

                if (wf != null &&
                    (caseUIStatus == CaseUIStatus.SetupNeedsReview ||
                     caseUIStatus == CaseUIStatus.SetupFailed))
                {
                    var context = new WorkflowOutcomeContext
                    {
                        WorkflowType = wf.Type,
                        CaseSetupWorkflowStatus = c.CaseSetupWorkflowStatus,
                        FailedStep = wf.FailedStepName,
                        LastSuccessfulStep = wf.LastSuccessfulStepName,
                        ErrorType = ""
                    };
                    nextStepGroups = _workflowNextStepService.GetNextSteps(context);
                }

                return new LegalCaseDto
                {
                    PublicId = c.PublicId,
                    CreatedOn = c.CreatedOn,
                    Source = c.Source,
                    SourceDocument = c.SourceDocument,
                    SourceLabel = EnumExtensions.GetDescription<CaseSource>((int)c.Source),
                    CaseTitle = c.CaseTitle,
                    CauseTitle = c.CauseTitle,
                    CaseNumber = c.CaseNumber,
                    CourtName = c.CourtName,

                    CaseUIStatus = caseUIStatus,
                    CaseUIStatusLabel = EnumExtensions.GetDescription<CaseUIStatus>((int)caseUIStatus),

                    CaseLifecycleStatus = c.CaseLifecycleStatus,
                    CaseLifecycleStatusLabel = EnumExtensions.GetDescription<CaseLifecycleStatus>((int)c.CaseLifecycleStatus),

                    CaseSetupWorkflowStatus = c.CaseSetupWorkflowStatus,
                    CaseSetupWorkflowStatusLabel = EnumExtensions.GetDescription<CaseSetupWorkflowStatus>((int)c.CaseSetupWorkflowStatus),

                    NextSteps = nextStepGroups,

                    SetupWorkflow = workflowSummary
                };
            }).ToList();

            return result;
        }
        public async Task<IEnumerable<LegalCaseAttachmentDto>> GetAllCaseDocumentsAsync(string saaSTenantId, string casePublicId)
        {
            var allCases = await _documentService.GetAllAsync(saaSTenantId);
            var caseDocuments = allCases.Where(cd => cd.PartitionKey == saaSTenantId && cd.LegalCasePublicId == casePublicId).ToList();

            List<LegalCaseAttachmentDto> attachmentDtos = new List<LegalCaseAttachmentDto>();

            if (caseDocuments is not null)
            {
                foreach (LegalCaseDocumentEntity attachment in caseDocuments)
                {
                    LegalCaseAttachmentDto a = new LegalCaseAttachmentDto();
                    a.FileName = attachment.FileName;
                    a.FilePublicId = attachment.PublicId;
                    a.UploadedOn = attachment.CreatedOn;
                    a.WorkflowExecutionPublicId = attachment.WorkflowExecutionPublicId;
                    a.IsIndexed = attachment.IsIndexed;
                    attachmentDtos.Add(a);
                }
                return attachmentDtos;
            }
            else
            {
                return null;
            }

            return attachmentDtos;
        }
        public async Task<List<LegalCaseDiaryEntryDto>> GetAllCaseDiaryEntriesAsync(string saaSTenantId, string casePublicId)
        {
            var caseDiaryEntries = (await _caseDiaryService.QueryAsync(
                saaSTenantId,
                d => d.LegalCasePublicId == casePublicId
            )).OrderByDescending(d => d.CreatedOn).ToList();

            List<LegalCaseDiaryEntryDto> caseDiaryEntriesDto = new List<LegalCaseDiaryEntryDto>();

            foreach(LegalCaseDiaryEntity caseDiaryEntity in caseDiaryEntries)
            {
                caseDiaryEntriesDto.Add(LegalCaseMapper.CaseDiaryEntityToDto(caseDiaryEntity));
            }

            return caseDiaryEntriesDto;
        }
        public async Task<LegalCaseDiaryEntryDto> GetCaseDiaryEntryAsync(string saaSTenantId, string caseDiaryPublicId)
        {
            var allDiaryEntries = await _caseDiaryService.GetAllAsync(saaSTenantId);
            if (allDiaryEntries is null)
                return null;

            var specificDiaryEntry = allDiaryEntries.Where(c => c.PublicId == caseDiaryPublicId).FirstOrDefault();
            if (specificDiaryEntry is null)
                return null;

            var caseDiaryEntrydto = LegalCaseMapper.CaseDiaryEntityToDto(specificDiaryEntry);

            return caseDiaryEntrydto;
        }
        /*public async Task<List<JsonElement>> SearchTenantDiariesAsync(string indexName, string saaSTenantId, string query, string? dateFilter = null)
        {
            List<JsonElement>  r = await _azureSearchIndexBuilder.SearchDocumentsAsync(indexName, query, saaSTenantId, dateFilter);
            return r;
        }*/
        public async Task<string> AttachDocumentToCaseAsync(string saaSTenantId, string casePublicId, string uploadedBy, string documentName)
        {
            // 1 Link document to claim
            var newCaseDocument = LegalCaseDocumentEntity.CreateNew(saaSTenantId, casePublicId, uploadedBy);
            newCaseDocument.FileName = documentName;
            newCaseDocument.LegalCasePublicId = casePublicId;

            await _documentService.UpsertAsync(newCaseDocument);

            _logger.LogInformation($"Document {newCaseDocument.PublicId} attached to claim {casePublicId}");

            return newCaseDocument.PublicId;
        }
        public async Task<string> SetDocumentToIndexingAsync(string saaSTenantId, string documentPublicId, string workflowExecutionPublicId)
        {
            var caseDocument = 
                await _documentService.QuerySingleAsync(saaSTenantId, log => log.PublicId == documentPublicId);

            if (caseDocument == null)
                throw new InvalidOperationException($"Case Document not found with PublicId = {documentPublicId}");

            caseDocument.WorkflowExecutionPublicId = workflowExecutionPublicId;
            caseDocument.IsIndexed = false;

            await _documentService.UpsertAsync(caseDocument);
            return caseDocument.PublicId;
        }
        public async Task<string> SetDocumentToIndexedAsync(string saaSTenantId, string casePublicId, string documentPublicId)
        {
            var caseDocument =
                await _documentService.QuerySingleAsync(saaSTenantId, log => log.PublicId == documentPublicId);

            if (caseDocument == null)
                throw new InvalidOperationException($"Case Document not found with PublicId = {documentPublicId}");

            /*caseDocument.WorkflowExecutionPublicId = workflowExecutionPublicId;*/
            caseDocument.IsIndexed = true;

            await _documentService.UpsertAsync(caseDocument);
            return caseDocument.PublicId;
        }
        public Task SetWorkflowIdAsync(string saaSTenantId, string casePublicId, string workflowPublicId, string updatedBy)
        {
            throw new NotImplementedException();
        }
        private static CaseSetupWorkflowStatus DeriveGridStatus(CaseSetupWorkflowStatus storedStatus, WorkflowExecutionDto? wf)
        {
            // 1️⃣ No workflow → trust stored DB status
            if (wf == null)
                return storedStatus;

            // 2️⃣ Workflow exists but still running
            if (!wf.IsProcessed)
                return CaseSetupWorkflowStatus.InProgress;

            // 3️⃣ Workflow completed successfully
            if (wf.IsSuccessful)
                return CaseSetupWorkflowStatus.Success;

            // 4️⃣ Workflow completed but partially processed → Needs review
            if (wf.CompletedStepCount > 0 &&
                wf.CompletedStepCount < wf.TotalSteps)
                return CaseSetupWorkflowStatus.NeedsReview;

            // 5️⃣ Explicit NeedsReview persisted in DB
            if (storedStatus == CaseSetupWorkflowStatus.NeedsReview)
                return CaseSetupWorkflowStatus.NeedsReview;

            // 6️⃣ Otherwise → failure
            return CaseSetupWorkflowStatus.Failed;
        }
        public static CaseSetupWorkflowStatus DeriveCaseSetupWorkflowStatus(LegalCaseEntity c, WorkflowExecutionDto? workflow)
        {
            // 1️⃣ Lifecycle overrides everything
            if (c.CaseLifecycleStatus == CaseLifecycleStatus.Active)
                return CaseSetupWorkflowStatus.NotApplicable;

            // 2️⃣ No workflow yet → awaiting setup
            if (workflow == null)
                return CaseSetupWorkflowStatus.Queued;

            // 3️⃣ Workflow started but not finished
            if (!workflow.IsProcessed)
                return CaseSetupWorkflowStatus.InProgress;

            // 4️⃣ Fully successful
            if (workflow.IsSuccessful)
                return CaseSetupWorkflowStatus.Success;

            // 5️⃣ Processed but failed
            return workflow.LastSuccessfulStepName != null
                ? CaseSetupWorkflowStatus.NeedsReview
                : CaseSetupWorkflowStatus.Failed;
        }
        public static CaseLifecycleStatus DeriveCaseLifecycleStatus(LegalCaseEntity c)
        {
            if (!string.IsNullOrEmpty(c.CaseNumber) || !string.IsNullOrEmpty(c.CaseTitle))
                return CaseLifecycleStatus.Active;

            return c.CaseLifecycleStatus;
        }
        public async Task SetCaseToQueryingReadyAsync(string saaSTenantId, string casePublicId)
        {
            var existingCase = await _caseService.QuerySingleAsync(saaSTenantId, log => log.PublicId == casePublicId);

            if (existingCase == null)
                throw new InvalidOperationException($"Case not found with PublicId = {casePublicId}");

            existingCase.CaseSetupWorkflowStatus = CaseSetupWorkflowStatus.NeedsReview;
            existingCase.CaseLifecycleStatus = CaseLifecycleStatus.SetupPartial;
            await _caseService.UpsertAsync(existingCase);
        }
        public static CaseUIStatus DeriveCaseGUIStatus(LegalCaseEntity c, WorkflowExecutionDto? wf)
        {
            // ------------------------------------------------------------
            // 1️⃣ ACTIVE CASES (highest priority)
            // ------------------------------------------------------------
            // Covers:
            // - Successfully created via workflow
            // - Manually created cases
            // - Legacy cases (no workflow, but usable)
            if (!string.IsNullOrWhiteSpace(c.CaseTitle) ||
                !string.IsNullOrWhiteSpace(c.CauseTitle) ||
                !string.IsNullOrWhiteSpace(c.CaseNumber) ||
                c.CaseLifecycleStatus == CaseLifecycleStatus.Active)
            {
                return CaseUIStatus.Active;
            }

            // ------------------------------------------------------------
            // 2️⃣ NO WORKFLOW YET (but setup expected)
            // ------------------------------------------------------------
            if (wf == null)
            {
                // Legacy draft OR newly created, awaiting workflow pickup
                return CaseUIStatus.SetupQueued;
            }

            // ------------------------------------------------------------
            // 3️⃣ WORKFLOW EXISTS
            // ------------------------------------------------------------
            if (!wf.IsProcessed)
            {
                // Queued vs InProgress distinction
                return wf.CreatedOn == null ? CaseUIStatus.SetupQueued : CaseUIStatus.SetupInProgress;
            }

            // ------------------------------------------------------------
            // 4️⃣ WORKFLOW FINISHED
            // ------------------------------------------------------------
            if (wf.IsSuccessful) return CaseUIStatus.Active;

            // Partial progress = Needs Review
            if (wf.CompletedStepCount > 0 || !string.IsNullOrEmpty(wf.LastSuccessfulStepName)) return CaseUIStatus.SetupNeedsReview;

            // ------------------------------------------------------------
            // 5️⃣ HARD FAILURE
            // ------------------------------------------------------------
            return CaseUIStatus.SetupFailed;
        }
        public async Task UpdateSetupStatusAsync(string saaSTenantId, string casePublicId, CaseSetupWorkflowStatus status, string updatedBy, string? error)
        {
            var c = await _caseService.QuerySingleAsync(saaSTenantId, r => r.PublicId == casePublicId);
            //c.CaseLifecycleStatus = CaseLifecycleStatus.SetupFailed;

            if (status == CaseSetupWorkflowStatus.Failed)
                c.CaseLifecycleStatus = CaseLifecycleStatus.SetupFailed;

            if (status == CaseSetupWorkflowStatus.Queued || status == CaseSetupWorkflowStatus.InProgress)
                // do nothing. CaseLifecycleStatus will be Draft

            c.CaseSetupWorkflowStatus = status;

            if (!string.IsNullOrEmpty(error))
                c.SetupFailureReason = error;

            await _caseService.UpsertAsync(c);
        }
        private static void ApplyPromotionOutcome(LegalCaseEntity legalCase, PromotionResult promotionResult, AIExtractedCase extractedCase)
        {
            legalCase.IsAIExtracted = true;
            legalCase.AIConfidenceScore = extractedCase.ExtractionMeta.ConfidenceScore;

            if (promotionResult.RequiresHumanReview)
            {
                legalCase.CaseSetupWorkflowStatus = CaseSetupWorkflowStatus.NeedsReview;

                legalCase.RecommendedAction = extractedCase.ExtractionMeta.RecommendedAction.Value;
            }
            else if (promotionResult.AnyPromoted)
            {
                legalCase.CaseSetupWorkflowStatus = CaseSetupWorkflowStatus.Success;
            }
            else
            {
                legalCase.CaseSetupWorkflowStatus = CaseSetupWorkflowStatus.Failed;
            }
        }

        public Task<List<JsonElement>> SearchTenantDiariesAsync(string indexName, string saaSTenantId, string query, string? dateFilter = null)
        {
            throw new NotImplementedException();
        }
    }
}

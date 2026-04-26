using CS.Base.Common;
using CS.Base.Domain.Case;
using CS.Base.Domain.ClassificationAI;
using CS.Base.Domain.DocumentAI.Models;
using CS.Base.Domain.DocumentExtraction;
using CS.Base.Domain.DocumentPreProcessing;
using CS.Base.Domain.Workflow;
using CS.Base.Enums;
using CS.Base.Interfaces.LegalGENIE;
using CS.Base.Interfaces.Llm;
using CS.Base.Interfaces.Storage;
using CS.Base.Interfaces.Workflow;
using CS.Infra.AzureStorage.Services;
using CS.Infra.OpenAI.Clients;
using CS.Infra.OpenAI.Exceptions;
using CS.Infra.OpenAI.Interfaces;
using CS.Infra.OpenAI.Models;
using CS.Infra.Pinecone;
using CS.Services.DocumentIndexing;
using CS.Services.LegalGenie.Exceptions;
using Microsoft.Graph.DeviceManagement.DeviceConfigurations.Item.GetOmaSettingPlainTextValueWithSecretReferenceValueId;
using Microsoft.Graph.Models;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.LegalGenie.Commands
{
    public class CreateCaseFromTextCommand: BaseCommand, IWorkflowFailureHandler
    {
        private readonly IWorkflowAuditService _workflowAuditService;
        private readonly string _saaSTenantId;
        private readonly string _workflowExecutionId;
        private readonly IOpenAILegalCaseClient _openAILegalCaseClient;
        private readonly ILegalCaseService _legalCaseService;
        private readonly PineconeRagService _pineconeRagService;
        private readonly IStorageService _blobStorageService;
        private readonly string _entityPublicId;
        private string _retrievedChunksText;
        private readonly IAIExecutionContextAccessor _aiContextAccessor;

        public CreateCaseFromTextCommand(
            string saaSTenantId, WorkflowTarget target, string workflowExecutionId
            , string entityPublicId
            , IWorkflowAuditService workflowAuditService
            , IOpenAILegalCaseClient openAILegalCaseClient
            , IStorageService blobStorageService
            , ILegalCaseService legalCaseService
            , PineconeRagService pineconeRagService
            , IAIExecutionContextAccessor aiContextAccessor
            ) : base(saaSTenantId, target, workflowExecutionId, workflowAuditService, aiContextAccessor)
        {
            _workflowAuditService = workflowAuditService;
            _saaSTenantId = saaSTenantId;
            _workflowExecutionId = workflowExecutionId;
            _entityPublicId = entityPublicId;
            _blobStorageService = blobStorageService;
            _openAILegalCaseClient = openAILegalCaseClient;
            _legalCaseService = legalCaseService;
            _pineconeRagService = pineconeRagService;
            _retrievedChunksText = string.Empty;
            _aiContextAccessor = aiContextAccessor;
        }
        public override string Name => nameof(CreateCaseFromTextCommand);
        public override string Description => nameof(CreateCaseFromTextCommand);
        protected override async Task ExecuteInternalAsync(WorkflowContext context)
        {
            try
            {
                string documentPublicId = context.Get<string>("DocumentPublicId");

                /*await _legalCaseService.SetDocumentToIndexedAsync(
                        _saaSTenantId,
                        _entityPublicId,
                        documentPublicId);*/

                //throw new Exception($"TEST Error @ CreateCaseFromTextCommand");
                var fileName = context.Get<string>("BlobFileName");

                await context.Logger.LogAsync(
                    context.SaaSTenantId, _target.EntityPublicId, context.workflowExecutionPublicId, Name, "",
                    $"{fileName}: Creating case");

                ConcurrentBag<PageExtractionResult> extractionResults = 
                    context.Get<ConcurrentBag<PageExtractionResult>>("ExtractionResults");

                string contextText = string.Empty;

                // 1. PREPARE & SORT
                // We sort first to ensure that for every file, the First page text 
                // appears before the Last page text.
                var sortedFiles = extractionResults
                    .Where(f => f.IsFirstPagesExcerpt || f.IsLastPagesExcerpt)
                    .OrderBy(f => f.FileName)                       // Group by File Name
                    .ThenByDescending(f => f.IsFirstPagesExcerpt);  // Ensure 'True' (First) comes before 'False' (Last)

                // 2. CREATE TASKS
                var downloadTasks = sortedFiles.Select(async file =>
                {
                    await context.Logger.LogAsync(
                        context.SaaSTenantId, _target.EntityPublicId, context.workflowExecutionPublicId, Name, "",
                        $"{fileName}: {file.FileName} -> Downloading");

                    // 'using var' keeps code flat and ensures disposal
                    using var stream = await _blobStorageService.DownloadFileAsync(file.FileUrl, file.FileName);

                    if (stream == null) return string.Empty; // Safety check

                    using var reader = new StreamReader(stream);
                    return await reader.ReadToEndAsync();
                });

                // 3. EXECUTE & JOIN
                // Task.WhenAll returns the array in the exact same order as the input tasks
                string[] downloadedTexts = await Task.WhenAll(downloadTasks);

                // Filter out empty strings (failed downloads) and join
                contextText = string.Join(Environment.NewLine, downloadedTexts.Where(t => !string.IsNullOrEmpty(t)));

                await context.Logger.LogAsync(
                        context.SaaSTenantId, _target.EntityPublicId, context.workflowExecutionPublicId, Name, "",
                        $"{fileName}: Merged file has {contextText.Length} characters");

                AIExtractedCase extractedCase = new AIExtractedCase();

                var orderedPages = context.Get<List<DocumentPage>>("ExtractedPages");
                contextText = string.Join(Environment.NewLine, orderedPages.Take(10).Select(p => p.Text));

                Console.WriteLine($"contextText: \n {contextText}");

                extractedCase = await _openAILegalCaseClient.ExtractCaseAsync(contextText);

                ExtractedCase newCase =
                    new ExtractedCase
                    {
                        CaseNumber = new StringField { Value = extractedCase.CaseIdentity.CaseNumber.Value.Value },
                        CaseTitle = new StringField { Value = extractedCase.CaseIdentity.CaseTitle.Value.Value },
                        CaseType = new StringField { Value = extractedCase.Classification.Category.Value.Value },
                        CourtName = new StringField { Value = extractedCase.Court.Name.Value.Value },
                        CauseTitle = new StringField { Value = extractedCase.CaseIdentity.CauseTitle.Value.Value }
                    };

                context.Set("CaseNumber", newCase.CaseNumber);

                await _legalCaseService.ProcessAndStoreLegalCaseAsync(_saaSTenantId, _entityPublicId, "system", extractedCase, newCase);
            }
            catch (OpenAIClientException ex)
            {
                // ✅ Preserve AI semantics
                await _legalCaseService.SetCaseToQueryingReadyAsync(_saaSTenantId, _entityPublicId);
                await HandleOpenAIFailureAsync(context, ex);
                throw; // let workflow engine decide final status
            }
            catch (Exception ex)
            {
                throw new CaseCreationException(
                    "Unexpected error while creating case",
                    ex);
            }
        }
        private async Task HandleOpenAIFailureAsync(WorkflowContext context, OpenAIClientException ex)
        {
            switch (ex.ErrorKind)
            {
                case OpenAIErrorKind.TokenLimitExceeded:
                    await context.Logger.LogAsync(
                        context.SaaSTenantId,
                        _target.EntityPublicId,
                        context.workflowExecutionPublicId,
                        Name,
                        "NeedsReview",
                        "Document too large for AI processing");
                    break;

                case OpenAIErrorKind.RateLimitExceeded:
                    await context.Logger.LogAsync(
                        context.SaaSTenantId,
                        _target.EntityPublicId,
                        context.workflowExecutionPublicId,
                        Name,
                        "RetryableFailure",
                        ex.Message);
                    break;

                case OpenAIErrorKind.InvalidRequest:
                    await context.Logger.LogAsync(
                        context.SaaSTenantId,
                        _target.EntityPublicId,
                        context.workflowExecutionPublicId,
                        Name,
                        "FatalFailure",
                        ex.Message);
                    break;

                default:
                    await context.Logger.LogAsync(
                        context.SaaSTenantId,
                        _target.EntityPublicId,
                        context.workflowExecutionPublicId,
                        Name,
                        "UnknownAIFailure",
                        ex.Message);
                    break;
            }
        }
        public async Task OnWorkflowFailedAsync(WorkflowFailureContext context)
        {
            // Example: indexing failed before case creation
            /*await _caseService.UpdateStatusAsync(
                context.Target.EntityPublicId,
                CaseLifecycleStatus.PendingInformation
            );*/
            if (context.FailedStepOrder == 5)
            {
                _legalCaseService.SetCaseToQueryingReadyAsync(_saaSTenantId, _entityPublicId);
            }
            if (context.FailedStepOrder < 4)
            {
                _legalCaseService.SetCaseToQueryingReadyAsync(_saaSTenantId, _entityPublicId);
            }
        }
    }
}

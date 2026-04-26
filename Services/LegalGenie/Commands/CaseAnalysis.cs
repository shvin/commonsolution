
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
using Microsoft.Graph.Models;
using Newtonsoft.Json;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.LegalGenie.Commands
{
    public class CaseAnalysis : BaseCommand, IWorkflowFailureHandler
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

        private static readonly Dictionary<string, string> _sectionQueries = new()
        {
            ["case_context"] = "case summary parties jurisdiction filing date court tribunal",
            ["dispute"] = "dispute facts allegations key issues background cause of action",
            ["claims"] = "monetary claims relief sought amount damages compensation prayer",
            ["defense"] = "defense arguments counterclaims objections written statement reply",
            ["evidence"] = "evidence exhibits documents produced witnesses affidavit proof",
            ["legal_reasoning"] = "applicable laws sections statutes legal basis provisions cited",
            ["outcome_assessment"] = "judgment order outcome verdict findings decree",
            ["next_steps"] = "pending actions hearings next date directions stay order",
            ["enforcement"] = "execution enforcement compliance attachment recovery"
        };

        public CaseAnalysis(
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
        public override string Name => nameof(CaseAnalysis);
        public override string Description => "Generate Case Summary";
        protected override async Task ExecuteInternalAsync(WorkflowContext context)
        {
            await Task.Delay(10000); // Wait for 2 seconds so thet Pinecone indexing is ready
            try
            {
                var blobPath = context.Get<string>("BlobPath");

                await context.Logger.LogAsync(
                    context.SaaSTenantId, _target.EntityPublicId, context.workflowExecutionPublicId, Name, "",
                    $"Generating Case Summary");

                var documentText = await BuildContextualDocumentAsync(_target.EntityPublicId);

                CaseAnalysisResult caseAnalysisResult = await _openAILegalCaseClient.SummarizeAsync(documentText);

                string caseAnalysisResultJson = JsonConvert.SerializeObject(caseAnalysisResult, Formatting.Indented);
                Console.WriteLine(caseAnalysisResultJson);

                long extractedBytes = 0;

                using (var ms = new MemoryStream(Encoding.UTF8.GetBytes(caseAnalysisResultJson)))
                {
                    extractedBytes = ms.Length;
                    await _blobStorageService.UploadFileAsync(blobPath, $"{_target.EntityPublicId}.caseAnalysisResult.json", ms);
                }

                CaseUIAnalysisResult caseUIAnalysisResult = 
                    await _openAILegalCaseClient.GenerateUIJSONAsync(JsonConvert.SerializeObject(caseAnalysisResult));

                string caseUIAnalysisResultJson = JsonConvert.SerializeObject(caseUIAnalysisResult, Formatting.Indented);
                Console.WriteLine(caseUIAnalysisResultJson);

                long extractedBytes1 = 0;

                using (var ms1 = new MemoryStream(Encoding.UTF8.GetBytes(caseUIAnalysisResultJson)))
                {
                    extractedBytes1 = ms1.Length;
                    await _blobStorageService.UploadFileAsync(blobPath, $"{_target.EntityPublicId}.caseUIAnalysisResultJson.json", ms1);
                }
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
        // ── Context Builder ───────────────────────────────────────────────────────
        private async Task<string> BuildContextualDocumentAsync(string caseId)
        {
            var allChunks = new List<RetrievedChunk>();

            // 1. Base broad retrieval
            var baseChunks = await _pineconeRagService.QueryPagesAsync(
                question: "legal case document summary facts parties claims",
                entityId: caseId,
                topK: 60
            );
            allChunks.AddRange(baseChunks);

            Console.WriteLine($"baseChunks -> \n {JsonConvert.SerializeObject(baseChunks, Formatting.Indented)}");

            // 2. Per-section targeted retrieval (runs in parallel for speed)
            var sectionTasks = _sectionQueries.Values.Select(query =>
                _pineconeRagService.QueryPagesAsync(
                    question: query,
                    entityId: caseId,
                    topK: 5
                )
            );

            var sectionResults = await Task.WhenAll(sectionTasks);

            Console.WriteLine($"sectionResults -> \n {JsonConvert.SerializeObject(sectionResults, Formatting.Indented)}");

            foreach (var result in sectionResults)
                allChunks.AddRange(result);

            // 3. Cross-query dedup — same GroupBy logic as your QueryPagesAsync
            var dedupedChunks = allChunks
                .GroupBy(c => (c.FileName, c.PageNumber))
                .Select(g => g.OrderByDescending(x => x.Score).First())
                .OrderBy(c => c.FileName)
                .ThenBy(c => c.PageNumber)
                .ToList();

            // 4. Token budget guard (~80k tokens for gpt-4.1 safety margin)
            var trimmed = TrimToTokenBudget(dedupedChunks, maxTokens: 80_000);

            Console.WriteLine($"trimmed -> \n {JsonConvert.SerializeObject(trimmed, Formatting.Indented)}");

            // 5. Format identical to your chat view
            return string.Join("\n\n", trimmed.Select((c, i) =>
                $"[{i + 1}] 📄 {c.FileName}, Page {c.PageNumber} (Score: {c.Score:F2})\n{c.Text}"));
        }

        // ── Token Budget Guard ────────────────────────────────────────────────────
        private static List<RetrievedChunk> TrimToTokenBudget(
            List<RetrievedChunk> chunks, int maxTokens)
        {
            // Rough estimate: 1 token ≈ 4 chars
            var charBudget = maxTokens * 4;
            var totalChars = 0;
            var kept = new List<RetrievedChunk>();

            foreach (var chunk in chunks)
            {
                var chunkLen = chunk.Text.Length;
                if (totalChars + chunkLen > charBudget) break;
                kept.Add(chunk);
                totalChars += chunkLen;
            }

            return kept;
        }
    }
}

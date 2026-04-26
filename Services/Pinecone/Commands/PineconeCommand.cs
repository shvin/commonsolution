using CS.Base.Domain.ClassificationAI;
using CS.Base.Domain.DocumentAI.Models;
using CS.Base.Utilities;
using CS.Infra.OpenAI.Models;
using CS.Infra.Pinecone;
using CS.Services.WorkflowEngine;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.LegalGenie.Commands
{
    public class PineconeCommand: BaseCommand
    {
        private readonly IWorkflowAuditService _workflowAuditService;
        private readonly string _saaSTenantId;
        private readonly string _workflowExecutionId;
        private readonly PineconeRagService _pineconeRagService;
        private readonly string _entityPublicId;
        private string _retrievedChunksText;
        private int _retrievedChunksCount;
        private readonly string _stepDescription;

        public PineconeCommand(
            string saaSTenantId, string workflowExecutionId, string stepDescription
            , string entityPublicId
            , IWorkflowAuditService workflowAuditService
            , PineconeRagService pineconeRagService
            ) : base(saaSTenantId, workflowExecutionId, workflowAuditService)
        {
            _workflowAuditService = workflowAuditService;
            _saaSTenantId = saaSTenantId;
            _stepDescription = stepDescription;
            _workflowExecutionId = workflowExecutionId;
            _entityPublicId = entityPublicId;
            _pineconeRagService = pineconeRagService;
            _retrievedChunksText = string.Empty;
            _retrievedChunksCount = 0;
        }

        public override string Name => nameof(PineconeCommand);

        public override string Description => _stepDescription;

        protected override async Task ExecuteInternalAsync(WorkflowContext context)
        {
            var pages = context.Get<List<DocumentPage>>("ExtractedPages");
            string fileName = context.Get<string>("BlobFileName");
            if (string.IsNullOrWhiteSpace(fileName))
            {
                fileName = "UnknownFile.pdf"; // or fallback logic
            }

            //string extractedText = context.Get<string>("ExtractedText");
            //var chunks = _pineconeRagService.ChunkDocument(extractedText);
            var chunksWithPages = _pineconeRagService.ChunkDocumentWithPages(pages);

            //await _pineconeRagService.UploadChunksWithPagesAsync(chunksWithPages, _entityPublicId, fileName);

            /*(bool isReady, string status, int attempts) = await _pineconeRagService.WaitForIndexReadinessAsync(
                documentId: _entityPublicId, 
                query: Pinecone.Utilities.PineconeQueries.IndexReadinessQuery);

            int topK = 15;

            // Get relevant chunks
            if (isReady)
            {
                var retrievedChunks = await _pineconeRagService.QueryAsync(
                    question: Pinecone.Utilities.PineconeQueries.ComprehensiveQuery,
                    documentId: _entityPublicId,
                    topK: topK);
                
                // Combine chunks
                _retrievedChunksText = string.Join("\n\n", retrievedChunks);
                context.Set("PineconeChunksText", _retrievedChunksText);

                _retrievedChunksCount = retrievedChunks.Count;
                context.Set("PineconeChunksCount", _retrievedChunksCount);
            }
            else
            {
                Console.WriteLine("⚠️ Skipping query since index did not become ready in time.");
                // ToDo: Handle fallback or manual review

                await base.LogCustomMessageAsync(context, $"Search abandoned. Attempts: {attempts}.  Pinecone message: {status}", success: false);

                context.Set("PineconeChunksText", _retrievedChunksText);
                context.Set("PineconeChunksCount", _retrievedChunksCount);

                // Abandon : Will not do. Extract snippet and send directly to CGPT
                *//*context.StopExecution = true;
                return;*//*
            }*/

            var readinessResult = await _pineconeRagService.WaitForIndexReadinessAsync(
                documentId: _entityPublicId, 
                testQuery: Pinecone.Utilities.PineconeQueries.IndexReadinessQuery);

            int topK = 15;

            if (readinessResult.IndexingDone)
            {
                // ✅ Index is ready, proceed to query Pinecone
                var retrievedChunks = await _pineconeRagService.QueryPagesAsync(
                    question: Pinecone.Utilities.PineconeQueries.ComprehensiveQuery,
                    entityId: _entityPublicId,
                    topK: topK
                );

                //_retrievedChunksText = string.Join("\n\n", retrievedChunks.Select(c => c.Content));
                /*_retrievedChunksText = 
                    string.Join(
                        "\n\n", 
                        retrievedChunks.Select(c => $"[Page {c.PageNumber}]\n{c.Content}"));
                _retrievedChunksCount = retrievedChunks.Count;*/
                _retrievedChunksText = string.Join(
                    "\n\n",
                    retrievedChunks.Select(c =>
                        $"[Page {c.PageNumber} | {c.FileName} | Score: {c.Score:F2}]\n{c.Text}")
                );
                /* ✅ Why This Refactor Helps
                 * Shows the source (FileName, PageNumber) for each chunk – helpful for logging or debugging.
                 * Includes the match confidence score (Score) – useful if you want to filter or sort 
                 * before sending to the LLM.
                 * Keeps formatting consistent with the new grouped JSON or UI panel you're using. 
                 */

                _retrievedChunksCount = retrievedChunks.Count;

                context.Set("PineconeChunksText", _retrievedChunksText);
                context.Set("PineconeChunksCount", _retrievedChunksCount);
            }
            else
            {
                // ⚠️ Index was not ready after retries
                Console.WriteLine("⚠️ Skipping Pinecone query: index not ready.");
                await base.LogCustomMessageAsync(
                    context,
                    $"❌ Index readiness failed after {readinessResult.IndexingAttempts} attempts. Message: {readinessResult.IndexingMessage}",
                    success: false
                );

                // Optional fallback setup (context is still populated)
                context.Set("PineconeChunksText", _retrievedChunksText);
                context.Set("PineconeChunksCount", _retrievedChunksCount);

                // Optionally stop execution
                // context.StopExecution = true;
                // return;
            }

            /*// First attempt
            var retrievedChunks = await _pineconeRagService.QueryAsync(
                    question: Pinecone.Utilities.PineconeQueries.ComprehensiveQuery,
                    documentId: _entityPublicId,
                    topK: topK);

            if (retrievedChunks == null || retrievedChunks.Count == 0)
            {
                // Retry with same query

                // ✅ Log the issue
                await base.LogCustomMessageAsync(context, $"No matches found. Retrying same query...using topK: {topK}", success: false);

                retrievedChunks = await _pineconeRagService.QueryAsync(
                    question: Pinecone.Utilities.PineconeQueries.ComprehensiveQuery,
                    documentId: _entityPublicId, topK: topK);

                if (retrievedChunks == null || retrievedChunks.Count == 0)
                {
                    // Retry with a more general query

                    topK = 20;
                    
                    // ✅ Log the issue
                    await base.LogCustomMessageAsync(context, $"No matches found. Trying a fallback query using topK: {topK}", success: false);

                    retrievedChunks = await _pineconeRagService.QueryAsync(
                        Pinecone.Utilities.PineconeQueries.FallbackQuery,
                        _entityPublicId, topK: topK);
                    
                    if (retrievedChunks == null || retrievedChunks.Count == 0)
                    {
                        // Abandon

                        context.StopExecution = true;
                        await base.LogCustomMessageAsync(context, $"Still no matches. Abandoning search", success: false);
                        
                        // Combine chunks
                        context.Set("PineconeChunksText", _retrievedChunksText);
                        context.Set("PineconeChunksCount", _retrievedChunksCount);
                        return;
                    }
                    else
                    {
                        // Combine chunks
                        _retrievedChunksText = string.Join("\n\n", retrievedChunks);
                        context.Set("PineconeChunksText", _retrievedChunksText);

                        _retrievedChunksCount = retrievedChunks.Count;
                        context.Set("PineconeChunksCount", _retrievedChunksCount);
                    }
                }
            }
            else
            {
                // Combine chunks
                _retrievedChunksText = string.Join("\n\n", retrievedChunks);
                context.Set("PineconeChunksText", _retrievedChunksText);

                _retrievedChunksCount = retrievedChunks.Count;
                context.Set("PineconeChunksCount", _retrievedChunksCount);
            }*/
        }
        protected override async Task AfterExecute(WorkflowContext context, CommandResult result)
        {
            result.Message = $"" +
                $"Retrieved {_retrievedChunksCount} chunks. " +
                $"Chunks are: {string.Concat(SnippetHelper.GetSnippetWithStartAndEnd(_retrievedChunksText))}";
            await base.AfterExecute(context, result);
        }
    }
}

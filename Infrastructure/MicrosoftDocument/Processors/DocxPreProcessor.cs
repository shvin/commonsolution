using CS.Base.Domain.DocumentAI.Models;
using CS.Base.Domain.DocumentExtraction;
using CS.Base.Domain.DocumentPreProcessing;
using CS.Base.Domain.Workflow;
using CS.Base.Enums;
using CS.Base.Helpers.DocumentPreProcessing;
using CS.Base.Interfaces.AzureTableStorage;
using CS.Base.Interfaces.DocumentPreProcessing;
using CS.Base.Interfaces.MicrosoftDocument;
using CS.Base.Interfaces.Storage;
using CS.Base.Utilities;
using DocumentFormat.OpenXml.InkML;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml;
using Formatting = Newtonsoft.Json.Formatting;

namespace CS.Infra.MicrosoftDocument.Processors
{
    public class DocxPreProcessor : IDocumentPreProcessor
    {
        private readonly IDocxExtractionStrategy _docxExtractionStrategy;
        private readonly IStorageService _blobStorageService;
        private readonly ILogger<DocxPreProcessor> _logger;
        private readonly IDocumentEntityService _documentEntityService;
        public DocxPreProcessor(
            IDocxExtractionStrategy docxExtractionStrategy
            , IStorageService blobStorageService
            , ILogger<DocxPreProcessor> logger
            , IDocumentEntityService documentEntityService)
        {
            _docxExtractionStrategy = docxExtractionStrategy;
            _blobStorageService = blobStorageService;
            _logger = logger;
            _documentEntityService = documentEntityService;
        }
        public bool CanHandle(DocumentType type)
            => type == DocumentType.Word;

        public async Task<IReadOnlyList<DocumentBatch>> ProcessAsync(DocumentPreProcessingRequest request)
        {
            try
            {
                WorkflowContext context = request.Context;

                await context.Logger.LogAsync(
                        context.SaaSTenantId, context.WorkflowTarget.EntityPublicId, context.workflowExecutionPublicId, context.CurrentStepName, "",
                        $"{request.FileName}: PreProcessing (splitting, if required)");

                Func<string, Task<Stream>> loader = path =>
                {
                    Stream stream = new MemoryStream(request.FileBytes);
                    return Task.FromResult(stream);
                };

                var meta = new DocumentMetadata(request.BlobPath, request.FileName, "docx", loader);

                var extractionResult =
                    await _docxExtractionStrategy.ExtractAsync(
                        meta, splitFiles: Array.Empty<DocumentBatch>(), file: null, startPage: 1);

                _logger.LogInformation(JsonConvert.SerializeObject(extractionResult, Formatting.Indented));

                var sections = extractionResult.DocumentPages;

                var results = new List<DocumentBatch>();

                var ranges = BuildRanges.Run(sections, 5);

                var excerpts = BuildExcerpts.Run(sections, 5);

                var batches = BatchBySize.Run(sections, request.BatchSize);

                /*if (sections.Count > 5)
                {
                    var firstFiveSections = sections.Take(5).ToList();

                    string mergedText = MergeSections(firstFiveSections);

                    string firstExcerptFileName = $"{request.FileName}_first_5_pages.txt";
                    string firstExcerptPath = $"{request.BlobPath}/excerpts";

                    var bytes = Encoding.UTF8.GetBytes(mergedText);

                    using (var ms = new MemoryStream(bytes))
                    {
                        await _blobStorageService.UploadFileAsync(firstExcerptPath, firstExcerptFileName, ms);
                    }

                    // Optionally add to result list
                    results.Add(new DocumentBatch
                    {
                        StartPage = 1,
                        EndPage = Math.Min(5, sections.Count),
                        FileName = firstExcerptFileName,
                        FileUrl = firstExcerptPath,
                        IsFirstPagesExcerpt = true
                    });

                    await context.Logger.LogAsync(
                        context.SaaSTenantId, context.WorkflowTarget.EntityPublicId, context.workflowExecutionPublicId, "PreProcessing", "",
                        $"{firstExcerptFileName}: Uploaded first 5 pages excerpt to storage.");

                }

                if (sections.Count > 10)
                {
                    var lastFiveSections = sections.Skip(Math.Max(0, sections.Count - 5)).ToList();
                    string mergedText = MergeSections(lastFiveSections);

                    string lastExcerptFileName = $"{request.FileName}_first_5_pages.txt";
                    string lastExcerptPath = $"{request.BlobPath}/excerpts";

                    var bytes = Encoding.UTF8.GetBytes(mergedText);

                    using (var ms = new MemoryStream(bytes))
                    {
                        await _blobStorageService.UploadFileAsync(lastExcerptPath, lastExcerptFileName, ms);
                    }

                    // Optionally add to result list
                    results.Add(new DocumentBatch
                    {
                        StartPage = 1,
                        EndPage = 5,
                        FileName = lastExcerptFileName,
                        FileUrl = lastExcerptPath,
                        IsFirstPagesExcerpt = true
                    });

                    await context.Logger.LogAsync(
                        context.SaaSTenantId, context.WorkflowTarget.EntityPublicId, context.workflowExecutionPublicId, "PreProcessing", "",
                        $"{lastExcerptFileName}: Uploaded last 5 pages excerpt to storage.");
                }

                if (sections.Count > 10)
                {
                    var middleSections = sections.Skip(5).Take(Math.Max(0, sections.Count - 10)).ToList();

                    await context.Logger.LogAsync(
                            context.SaaSTenantId, context.WorkflowTarget.EntityPublicId, context.workflowExecutionPublicId, "PreProcessing", "",
                            $"{request.FileName}: Creating batches from {middleSections.Count} Pages");

                    var batches = BatchSections(middleSections, request.BatchSize).ToList();

                    await context.Logger.LogAsync(
                            context.SaaSTenantId, context.WorkflowTarget.EntityPublicId, context.workflowExecutionPublicId, "PreProcessing", "",
                            $"{request.FileName}: Created {batches.Count} batches.");

                    int maxParallelism = 8;

                    await Parallel.ForEachAsync(Enumerable.Range(0, batches.Count),
                    new ParallelOptions { MaxDegreeOfParallelism = maxParallelism },
                    async (batchIndex, ct) =>
                    {
                        try
                        {
                            var batch = batches[batchIndex];

                            int startSection = batch.First().PageNumber;
                            int endSection = batch.Last().PageNumber;

                            string batchFileName =
                                $"{request.FileName}_sections_{startSection}-{endSection}.txt";

                            string batchPath = $"{request.BlobPath}/splits";

                            await context.Logger.LogAsync(
                                context.SaaSTenantId,
                                context.WorkflowTarget.EntityPublicId,
                                context.workflowExecutionPublicId,
                                "PreProcessing",
                                "",
                                $"{request.FileName}: {batchIndex + 1} -> {batchFileName}: Creating from {startSection}-{endSection}."
                            );

                            // ✅ 1. Merge sections instead of PDF pages
                            string mergedText = MergeSections(batch);

                            byte[] contentBytes = Encoding.UTF8.GetBytes(mergedText);

                            // ✅ 2. Upload
                            using (var ms = new MemoryStream(contentBytes))
                            {
                                await _blobStorageService.UploadFileAsync(
                                    batchPath,
                                    batchFileName,
                                    ms);
                            }

                            results.Add(new DocumentBatch
                            {
                                StartPage = startSection,
                                EndPage = endSection,
                                FileName = batchFileName,
                                FileUrl = batchPath
                            });

                            // ---------------------------
                            // 3. SAS creation (UNCHANGED)
                            // ---------------------------

                            string? sasUrl = await RetryPolicy.ExecuteWithRetryAsync(
                                async () => await _blobStorageService.GetPublicFileUrlAsync(
                                    batchPath,
                                    batchFileName,
                                    TimeSpan.FromMinutes(30)),
                                shouldRetry: url => string.IsNullOrWhiteSpace(url),
                                maxRetries: 10,
                                initialDelayMs: 500
                            );

                            if (string.IsNullOrWhiteSpace(sasUrl))
                                return;

                            // ---------------------------
                            // 4. Blob readiness (UNCHANGED)
                            // ---------------------------

                            bool isReady = await RetryPolicy.ExecuteWithRetryAsync(
                                async () => await WaitForBlobReadableAsync(sasUrl),
                                shouldRetry: ready => !ready,
                                maxRetries: 10,
                                initialDelayMs: 500
                            );

                            if (!isReady)
                                return;
                        }
                        catch (Exception ex)
                        {
                            throw new DocumentPreProcessingFailedException(
                                $"{request.FileName}: {batchIndex + 1} -> ERROR — {ex.Message}",
                                ex);
                        }
                    });
                }*/

                string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(request.FileName);

                if (ranges.First.Any())
                {
                    /*var firstFiveSections = sections.Take(5).ToList();

                    string mergedText = MergeSections(firstFiveSections);

                    string firstExcerptFileName = $"{request.FileName}_first_5_pages.txt";
                    string firstExcerptPath = $"{request.BlobPath}/excerpts";

                    var bytes = Encoding.UTF8.GetBytes(mergedText);*/

                    //byte[] sectionsBytes = MergeSectionsBytes(ranges.First);

                    /*using (var ms = new MemoryStream(bytes))
                    {
                        await _blobStorageService.UploadFileAsync(firstExcerptPath, firstExcerptFileName, ms);
                    }

                    // Optionally add to result list
                    results.Add(new DocumentBatch
                    {
                        StartPage = 1,
                        EndPage = Math.Min(5, sections.Count),
                        FileName = firstExcerptFileName,
                        FileUrl = firstExcerptPath,
                        IsFirstPagesExcerpt = true
                    });*/

                    List<DocumentBatch> firstBatches = 
                        await ProcessBatchesAsync(
                            new List<List<DocumentPage>> { excerpts.First }, MergeSectionsBytes, 
                            $"{fileNameWithoutExtension}", $"{request.BlobPath}/excerpts",
                            "PreProcessing", context, true, false);
                    
                    results.AddRange(firstBatches);
                }

                if (ranges.HasCore)
                {
                    List<DocumentBatch> coreBatches =
                        await ProcessBatchesAsync(
                            batches, MergeSectionsBytes,
                            $"{fileNameWithoutExtension}", $"{request.BlobPath}/splits",
                            "PreProcessing", context, false, false);
                    
                    results.AddRange(coreBatches);
                }

                if (ranges.HasLast)
                {
                    List<DocumentBatch> lastBatches =
                        await ProcessBatchesAsync(
                            new List<List<DocumentPage>> { excerpts.Last }, MergeSectionsBytes,
                            $"{fileNameWithoutExtension}", $"{request.BlobPath}/excerpts",
                            "PreProcessing", context, false, true);

                    results.AddRange(lastBatches);
                }

                await context.Logger.LogAsync(
                        context.SaaSTenantId, context.WorkflowTarget.EntityPublicId, context.workflowExecutionPublicId, "PreProcessing", "",
                        $"Adding {JsonConvert.SerializeObject(results, Formatting.Indented)} to DocumentEntity");

                await _documentEntityService.SaveDocumentBatchesAsync(request.SaaSTenantId, request.DocumentPublicId, "system", results);

                return results;
            }
            catch (Exception ex)
            {
                throw new DocumentPreProcessingFailedException(
                    $"{request.FileName}: Unexpected error while splitting Docs",
                    ex);
            }
        }
        byte[] MergeSectionsBytes(List<DocumentPage> sections)
        {
            var text = MergeSections(sections);
            return Encoding.UTF8.GetBytes(text);
        }
        public static string MergeSections(IReadOnlyList<DocumentPage> sections)
        {
            if (sections == null || sections.Count == 0)
                return string.Empty;

            var orderedSections = sections.OrderBy(s => s.PageNumber);

            var sb = new StringBuilder();

            foreach (var section in orderedSections)
            {
                sb.AppendLine($"--- SECTION {section.PageNumber} ---");
                sb.AppendLine(section.Text);
                sb.AppendLine(); // section separator
            }

            return sb.ToString().Trim();
        }
        public static List<List<T>> BatchSections<T>(IReadOnlyList<T> items, int batchSize)
        {
            var batches = new List<List<T>>();

            for (int i = 0; i < items.Count; i += batchSize)
            {
                batches.Add(items.Skip(i).Take(batchSize).ToList());
            }

            return batches;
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
        public async Task<List<DocumentBatch>> ProcessBatchesAsync<T>(
            List<List<T>> batches, Func<List<T>, byte[]> mergeFunc,
            string originalFileName, string originalFilePath, string stepName, WorkflowContext context,
            bool isFirstPagesExcerpt, bool isLastPagesExcerpt)
        {
            var results = new ConcurrentBag<DocumentBatch>();

            int maxParallelism = 8;

            await Parallel.ForEachAsync(
                Enumerable.Range(0, batches.Count),
                new ParallelOptions { MaxDegreeOfParallelism = maxParallelism },
                async (batchIndex, ct) =>
                {
                    var batch = batches[batchIndex];

                    int start = GetSequence(batch.First());
                    int end = GetSequence(batch.Last());

                    string fileName =
                        $"{originalFileName}_{start}-{end}.txt";

                    string batchPath = $"{originalFilePath}";

                    // ✅ Merge (PDF or DOCX specific)
                    byte[] contentBytes = mergeFunc(batch);

                    using var ms = new MemoryStream(contentBytes);

                    await _blobStorageService.UploadFileAsync(
                        batchPath,
                        fileName,
                        ms);

                    results.Add(new DocumentBatch
                    {
                        StartPage = start,
                        EndPage = end,
                        FileName = fileName,
                        FileUrl = batchPath,
                        IsFirstPagesExcerpt = isFirstPagesExcerpt,
                        IsLastPagesExcerpt = isLastPagesExcerpt
                    });

                    await context.Logger.LogAsync(
                        context.SaaSTenantId, context.WorkflowTarget.EntityPublicId, context.workflowExecutionPublicId, "PreProcessing", "",
                        $"{fileName}: Uploaded to {batchPath}");
                });

            return results.ToList();
        }
        private static int GetSequence<T>(T item)
        {
            return item switch
            {
                SplitPage p => p.PageNumber,
                DocumentPage s => s.PageNumber,
                _ => throw new InvalidOperationException("Unknown logical unit")
            };
        }
    }
}

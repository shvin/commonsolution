using CS.Base.Domain.DocumentExtraction;
using CS.Base.Domain.DocumentPreProcessing;
using CS.Base.Interfaces.Storage;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.PortableExecutable;
using System.Text;
using System.Threading.Tasks;
using CS.Base.Interfaces.Pdf;
using CS.Base.Interfaces.DocumentPreProcessing;
using CS.Base.Utilities;
using CS.Base.Interfaces.AzureTableStorage;
using CS.Base.Domain.Workflow;
using CS.Services.DocumentPreProcessing;
using DocumentPreProcessingFailedException = CS.Services.DocumentPreProcessing.DocumentPreProcessingFailedException;

namespace DocumentPreProcessing.Services
{
    public class PdfSplitter : IPdfSplitter
    {
        private readonly IBatchGroupingService _batchService;
        private readonly IStorageService _blobStorageService;
        private readonly ILogger<PdfSplitter> _logger;
        private readonly IPdfService _pdfService;
        private readonly IDocumentEntityService _documentEntityService;
        public PdfSplitter(
            IBatchGroupingService batchService,
            IStorageService blobStorageService,
            IDocumentEntityService documentEntityService,
            IPdfService pdfService,
            ILogger<PdfSplitter> logger)
        {
            _pdfService = pdfService;
            _batchService = batchService;
            _blobStorageService = blobStorageService;
            _logger = logger;
            _documentEntityService = documentEntityService;
        }

        public async Task<IReadOnlyList<DocumentBatch>> SplitPdfAsync(
            string documentPublicId,
            string saaSTenantId,
            byte[] fileBytes,
            string originalFileName,
            string originalFilePath,
            int batchSize,
            string stepName,
            WorkflowContext context)
        {
            try
            {
                var results = new List<DocumentBatch>();

                // 1: Split PDF into individual pages (in-memory)
                await context.Logger.LogAsync(
                        context.SaaSTenantId, context.WorkflowTarget.EntityPublicId, context.workflowExecutionPublicId, stepName, "",
                        $"{originalFileName}: Using PDF splitter");

                var splitPages = _pdfService.SplitToPagesAsync(fileBytes, stepName, context);

                await context.Logger.LogAsync(
                        context.SaaSTenantId, context.WorkflowTarget.EntityPublicId, context.workflowExecutionPublicId, stepName, "",
                        $"{originalFileName}: PDF split into {splitPages.Count} pages.");

                //------------------------------------------------------------
                //  Extract & Upload First 5 and Last 5 Page Excerpts
                //------------------------------------------------------------

                await context.Logger.LogAsync(
                        context.SaaSTenantId, context.WorkflowTarget.EntityPublicId, context.workflowExecutionPublicId, stepName, "",
                        $"{originalFileName}: Creating first 5 pages excerpt.");

                var first5Pages = splitPages.Take(5).ToList();
                if (first5Pages.Any())
                {
                    byte[] firstExcerptPdf = MergePages(first5Pages);

                    string firstExcerptFileName = $"{originalFileName}_first_5_pages.pdf";
                    string firstExcerptPath = $"{originalFilePath}/excerpts";

                    using (var ms = new MemoryStream(firstExcerptPdf))
                    {
                        await _blobStorageService.UploadFileAsync(firstExcerptPath, firstExcerptFileName, ms);
                    }

                    // Optionally add to result list
                    results.Add(new DocumentBatch
                    {
                        StartPage = first5Pages.First().PageNumber,
                        EndPage = first5Pages.Last().PageNumber,
                        FileName = firstExcerptFileName,
                        FileUrl = firstExcerptPath,
                        IsFirstPagesExcerpt = true
                    });

                    await context.Logger.LogAsync(
                        context.SaaSTenantId, context.WorkflowTarget.EntityPublicId, context.workflowExecutionPublicId, stepName, "",
                        $"{firstExcerptFileName}: Uploaded first 5 pages excerpt to storage.");
                }

                await context.Logger.LogAsync(
                        context.SaaSTenantId, context.WorkflowTarget.EntityPublicId, context.workflowExecutionPublicId, stepName, "",
                        $"{originalFileName}: Creating last 5 pages excerpt");

                var last5Pages = splitPages.TakeLast(5).ToList();
                if (last5Pages.Any())
                {
                    byte[] lastExcerptPdf = MergePages(last5Pages);

                    string lastExcerptFileName = $"{originalFileName}_last_5_pages.pdf";
                    string lastExcerptPath = $"{originalFilePath}/excerpts";

                    using (var ms = new MemoryStream(lastExcerptPdf))
                    {
                        await _blobStorageService.UploadFileAsync(lastExcerptPath, lastExcerptFileName, ms);
                    }

                    // Optionally add to results list
                    results.Add(new DocumentBatch
                    {
                        StartPage = last5Pages.First().PageNumber,
                        EndPage = last5Pages.Last().PageNumber,
                        FileName = lastExcerptFileName,
                        FileUrl = lastExcerptPath,
                        IsLastPagesExcerpt = true
                    });

                    await context.Logger.LogAsync(
                        context.SaaSTenantId, context.WorkflowTarget.EntityPublicId, context.workflowExecutionPublicId, stepName, "",
                        $"{lastExcerptFileName}: Uploaded last 5 pages excerpt to storage.");
                }

                // ---------------------------------------------
                // 2: Split pages into batches
                // ---------------------------------------------

                await context.Logger.LogAsync(
                        context.SaaSTenantId, context.WorkflowTarget.EntityPublicId, context.workflowExecutionPublicId, stepName, "",
                        $"{originalFileName}: Creating batches from {splitPages.Count} Pages");

                var batches = BatchPages(splitPages, batchSize).ToList();

                await context.Logger.LogAsync(
                        context.SaaSTenantId, context.WorkflowTarget.EntityPublicId, context.workflowExecutionPublicId, stepName, "",
                        $"{originalFileName}: Created {batches.Count} batches.");

                for (int i = 0; i < batches.Count; i++)
                {
                    var batch = batches[i];
                    int startPage = batch.First().PageNumber;
                    int endPage = batch.Last().PageNumber;
                }

                // ---------------------------------------------
                // 3: Merge each batch into pdf and upload into storage
                // ---------------------------------------------

                await context.Logger.LogAsync(
                        context.SaaSTenantId, context.WorkflowTarget.EntityPublicId, context.workflowExecutionPublicId, stepName, "",
                        $"{originalFileName}: Creating individual PDFs for {batches.Count} batches.");

                var batchResults = new ConcurrentBag<(int StartPage, string Json)>();
                var pageExtractionResults = new List<PageExtractionResult>(capacity: 500);

                int maxParallelism = 8;

                // Config
                const int maxSasRetries = 10;
                const int maxBlobReadyRetries = 10;
                TimeSpan sasRetryDelay = TimeSpan.FromSeconds(2);
                TimeSpan blobReadyRetryDelay = TimeSpan.FromSeconds(2);

                await Parallel.ForEachAsync(
                    Enumerable.Range(0, batches.Count),
                    new ParallelOptions { MaxDegreeOfParallelism = maxParallelism },
                    async (batchIndex, ct) =>
                    {
                        try
                        {
                            var batch = batches[batchIndex];
                            int startPage = batch.First().PageNumber;
                            int endPage = batch.Last().PageNumber;

                            string batchFileName = $"{originalFileName}_pages_{startPage}-{endPage}.pdf";
                            string batchPath = $"{originalFilePath}/splits";

                            await context.Logger.LogAsync(
                                context.SaaSTenantId, context.WorkflowTarget.EntityPublicId, context.workflowExecutionPublicId, stepName, "",
                                $"{originalFileName}: {batchIndex + 1} -> {batchFileName}: Creating from {startPage}-{endPage}.");

                            // 1. Merge
                            byte[] mergedBatchPdf = MergePages(batch);

                            // 2. Upload
                            using (var ms = new MemoryStream(mergedBatchPdf))
                            {
                                await _blobStorageService.UploadFileAsync(batchPath, batchFileName, ms);
                            }

                            results.Add(new DocumentBatch
                            {
                                StartPage = startPage,
                                EndPage = endPage,
                                FileName = batchFileName,
                                FileUrl = batchPath
                            });

                            // ---------------------------
                            // 3. Retry until SAS is created
                            // ---------------------------

                            await context.Logger.LogAsync(
                                context.SaaSTenantId, context.WorkflowTarget.EntityPublicId, context.workflowExecutionPublicId, stepName, "",
                                $"{originalFileName}: {batchIndex + 1} -> {batchFileName}: Creating SAS URL.");

                            string? sasUrl = await RetryPolicy.ExecuteWithRetryAsync(
                                async () => await _blobStorageService.GetPublicFileUrlAsync(
                                    batchPath, batchFileName, TimeSpan.FromMinutes(30)),
                                shouldRetry: url => string.IsNullOrWhiteSpace(url),
                                maxRetries: 10,
                                initialDelayMs: 500  // exponential backoff will apply
                            );

                            if (string.IsNullOrWhiteSpace(sasUrl))
                            {
                                await context.Logger.LogAsync(
                                    context.SaaSTenantId, context.WorkflowTarget.EntityPublicId, context.workflowExecutionPublicId, stepName, "",
                                    $"{originalFileName}: {batchIndex + 1} -> {batchFileName}: Failed creating SAS URL.");
                                return;
                            }

                            // ---------------------------
                            // 4. Retry blob readiness check
                            // ---------------------------

                            await context.Logger.LogAsync(
                                    context.SaaSTenantId, context.WorkflowTarget.EntityPublicId, context.workflowExecutionPublicId, stepName, "",
                                    $"{originalFileName}: {batchIndex + 1} -> {batchFileName}: Checking BLOB readiness.");

                            bool isReady = await RetryPolicy.ExecuteWithRetryAsync(
                                async () => await WaitForBlobReadableAsync(sasUrl),
                                shouldRetry: ready => !ready,
                                maxRetries: 10,
                                initialDelayMs: 500
                            );

                            if (!isReady)
                            {
                                await context.Logger.LogAsync(
                                    context.SaaSTenantId, context.WorkflowTarget.EntityPublicId, context.workflowExecutionPublicId, stepName, "",
                                    $"{originalFileName}: {batchIndex + 1} -> {batchFileName}: FAILED — Blob not readable after 10 retries.");
                                return;
                            }

                            await context.Logger.LogAsync(
                                context.SaaSTenantId, context.WorkflowTarget.EntityPublicId, context.workflowExecutionPublicId, stepName, "",
                                $"{originalFileName}: {batchIndex + 1} -> {batchFileName}: Successfully processed.");
                        }
                        catch (Exception ex)
                        {
                            throw new DocumentPreProcessingFailedException(
                                $"{originalFileName}: {batchIndex + 1} -> ERROR — {ex.Message}",
                                ex);
                        }
                    }
                );

                await _documentEntityService.SaveDocumentBatchesAsync(saaSTenantId, documentPublicId, "system", results);

                return results;
            }
            catch (Exception ex)
            {
                throw new DocumentPreProcessingFailedException(
                    $"{originalFileName}: Unexpected error while splitting pdf",
                    ex);
            }
        }
        public static List<List<SplitPage>> BatchPages(IReadOnlyList<SplitPage> pages, int batchSize)
        {
            var batches = new List<List<SplitPage>>();

            for (int i = 0; i < pages.Count; i += batchSize)
            {
                batches.Add(pages.Skip(i).Take(batchSize).ToList());
            }

            return batches;
        }
        public static byte[] MergePages(List<SplitPage> pagePdfs)
        {
            var output = new PdfSharpCore.Pdf.PdfDocument();

            foreach (var splitPage in pagePdfs)
            {
                using var ms = new MemoryStream(splitPage.Bytes);
                var input = PdfSharpCore.Pdf.IO.PdfReader.Open(ms, PdfSharpCore.Pdf.IO.PdfDocumentOpenMode.Import);

                output.AddPage(input.Pages[0]); // 1 page PDF
            }

            using var outMs = new MemoryStream();
            output.Save(outMs, false);
            return outMs.ToArray();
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
        private async Task<DocumentBatch> CreateExcerptAsync(string label, IEnumerable<SplitPage> pages, string originalFileName, string filePath)
        {
            var list = pages.ToList();
            if (!list.Any())
                return null;

            string fileName = $"{originalFileName}_{label}.pdf";
            string outputPath = $"{filePath}/excerpts";

            byte[] pdfBytes = MergePages(list);

            using (var ms = new MemoryStream(pdfBytes))
                await _blobStorageService.UploadFileAsync(outputPath, fileName, ms);

            return new DocumentBatch
            {
                StartPage = list.First().PageNumber,
                EndPage = list.Last().PageNumber,
                FileName = fileName
            };
        }

    }
}

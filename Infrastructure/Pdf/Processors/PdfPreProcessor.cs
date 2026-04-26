using CS.Base.Domain.DocumentAI.Models;
using CS.Base.Domain.DocumentExtraction;
using CS.Base.Domain.DocumentPreProcessing;
using CS.Base.Domain.Workflow;
using CS.Base.Enums;
using CS.Base.Helpers.DocumentPreProcessing;
using CS.Base.Interfaces.AzureTableStorage;
using CS.Base.Interfaces.DocumentPreProcessing;
using CS.Base.Interfaces.MicrosoftDocument;
using CS.Base.Interfaces.Pdf;
using CS.Base.Interfaces.Storage;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static System.Collections.Specialized.BitVector32;

namespace CS.Infra.Pdf.Processors
{
    public class PdfPreProcessor : IDocumentPreProcessor
    {
        private readonly IBatchGroupingService _batchService;
        private readonly IStorageService _blobStorageService;
        private readonly ILogger<PdfPreProcessor> _logger;
        private readonly IPdfService _pdfService;
        private readonly IPdfSplitter _pdfSplitter;
        private readonly IDocumentEntityService _documentEntityService;
        private readonly IDocxExtractionStrategy _docxExtractionStrategy;
        public PdfPreProcessor(
            IDocxExtractionStrategy docxExtractionStrategy
            , IPdfService pdfService
            , IPdfSplitter pdfSplitter
            , IStorageService blobStorageService
            , ILogger<PdfPreProcessor> logger
            , IDocumentEntityService documentEntityService)
        {
            _docxExtractionStrategy = docxExtractionStrategy;
            _pdfService = pdfService;
            _pdfSplitter = pdfSplitter;
            _blobStorageService = blobStorageService;
            _logger = logger;
            _documentEntityService = documentEntityService;
        }
        public bool CanHandle(DocumentType type)
            => type == DocumentType.Pdf;

        public async Task<IReadOnlyList<DocumentBatch>> ProcessAsync(DocumentPreProcessingRequest request)
        {
            try
            {
                /*IReadOnlyList<DocumentBatch> splitFiles =
                    await _pdfSplitter.SplitPdfAsync(
                        request.DocumentPublicId, request.SaaSTenantId
                        , request.FileBytes, request.FileName, request.BlobPath
                        , request.BatchSize, request.Context.CurrentStepName, request.Context);


                return splitFiles;*/

                WorkflowContext context = request.Context;

                await context.Logger.LogAsync(
                        context.SaaSTenantId, context.WorkflowTarget.EntityPublicId, context.workflowExecutionPublicId, context.CurrentStepName, "",
                        $"{request.FileName}: PreProcessing (splitting, if required)");

                Func<string, Task<Stream>> loader = path =>
                {
                    Stream stream = new MemoryStream(request.FileBytes);
                    return Task.FromResult(stream);
                };

                var splitPages = _pdfService.SplitToPagesAsync(request.FileBytes, context.CurrentStepName, context);

                await context.Logger.LogAsync(
                        context.SaaSTenantId, context.WorkflowTarget.EntityPublicId, context.workflowExecutionPublicId, context.CurrentStepName, "",
                        $"{request.FileName}: PDF split into {splitPages.Count} pages.");

                var results = new List<DocumentBatch>();

                var ranges = BuildRanges.Run(splitPages, 5);

                var excerpts = BuildExcerpts.Run(splitPages, 5);

                var batches = BatchBySize.Run(splitPages, request.BatchSize);

                string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(request.FileName);

                if (ranges.First.Any())
                {
                    await context.Logger.LogAsync(
                        context.SaaSTenantId, context.WorkflowTarget.EntityPublicId, context.workflowExecutionPublicId, context.CurrentStepName, "",
                        $"{request.FileName}: Creating excerpt of first {excerpts.First.Count} pages.");

                    List<DocumentBatch> firstBatches =
                        await ProcessBatchesAsync(
                            new List<List<SplitPage>> { excerpts.First }, MergePages,
                            $"{fileNameWithoutExtension}", $"{request.BlobPath}/excerpts",
                            "PreProcessing", context, true, false);

                    results.AddRange(firstBatches);
                }
                if (ranges.HasCore)
                {
                    await context.Logger.LogAsync(
                        context.SaaSTenantId, context.WorkflowTarget.EntityPublicId, context.workflowExecutionPublicId, context.CurrentStepName, "",
                        $"{request.FileName}: Creating document of core {ranges.Core.Count} pages.");

                    List<DocumentBatch> coreBatches =
                        await ProcessBatchesAsync(
                            batches, MergePages,
                            $"{fileNameWithoutExtension}", $"{request.BlobPath}/splits",
                            "PreProcessing", context, false, false);

                    results.AddRange(coreBatches);
                }
                if (ranges.HasLast)
                {
                    await context.Logger.LogAsync(
                        context.SaaSTenantId, context.WorkflowTarget.EntityPublicId, context.workflowExecutionPublicId, context.CurrentStepName, "",
                        $"{request.FileName}: Creating excerpt of last {excerpts.Last.Count} pages.");

                    List<DocumentBatch> lastBatches =
                        await ProcessBatchesAsync(
                            new List<List<SplitPage>> { excerpts.Last }, MergePages,
                            $"{fileNameWithoutExtension}", $"{request.BlobPath}/excerpts",
                            "PreProcessing", context, false, true);

                    results.AddRange(lastBatches);
                }

                await _documentEntityService.SaveDocumentBatchesAsync(request.SaaSTenantId, request.DocumentPublicId, "system", results);

                return results;
            }
            catch (Exception ex)
            {
                throw new DocumentPreProcessingFailedException(
                    $"{request.FileName}: Unexpected error while splitting document",
                    ex);
            }
            return null;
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
        byte[] MergeSectionsBytes(List<SplitPage> sections)
        {
            var text = MergeSections(sections);
            return Encoding.UTF8.GetBytes(text);
        }
        public static string MergeSections(IReadOnlyList<SplitPage> sections)
        {
            if (sections == null || sections.Count == 0)
                return string.Empty;

            var orderedSections = sections.OrderBy(s => s.PageNumber);

            var sb = new StringBuilder();

            foreach (var section in orderedSections)
            {
                sb.AppendLine($"--- SECTION {section.PageNumber} ---");
                //sb.AppendLine(section.Text);
                sb.AppendLine(); // section separator
            }

            return sb.ToString().Trim();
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
                        $"{originalFileName}_{start}-{end}.pdf";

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

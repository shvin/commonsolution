using CS.Base.Domain.DocumentAI.Models;
using CS.Base.Domain.DocumentExtraction;
using CS.Base.Domain.DocumentPreProcessing;
using CS.Base.Domain.Workflow;
using CS.Base.Enums;
using CS.Base.Interfaces.DocumentExtraction;
using CS.Base.Interfaces.Llm;
using CS.Base.Interfaces.Storage;
using CS.Base.Interfaces.Workflow;
using CS.Services.DocumentExtraction.Services;
using iText.Commons.Utils;
using Microsoft.Graph.Models;
using Newtonsoft.Json;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UglyToad.PdfPig.Graphics.Operations.PathPainting;

namespace CS.Services.DocumentExtraction.Commands
{
    public class DocumentExtractionCommand : BaseCommand
    {
        private readonly IExtractionStrategyFactory _strategyFactory;
        private readonly IDocumentExtractionLoggerService _documentExtractionLoggerService;
        private readonly string _saaSTenantId;
        private readonly string _workflowExecutionId;
        private readonly IStorageService _blobStorageService;
        private readonly IAIExecutionContextAccessor _aiContextAccessor;
        public DocumentExtractionCommand(
            string saaSTenantId, WorkflowTarget target,string workflowExecutionId, IWorkflowAuditService workflowAuditService,
            IStorageService blobStorageService,
            IExtractionStrategyFactory strategyFactory,
            IDocumentExtractionLoggerService documentExtractionLoggerService, IAIExecutionContextAccessor aiContextAccessor)
            : base(saaSTenantId, target, workflowExecutionId, workflowAuditService, aiContextAccessor)
        {
            _strategyFactory = strategyFactory;
            _blobStorageService = blobStorageService;
            _documentExtractionLoggerService = documentExtractionLoggerService;
            _aiContextAccessor = aiContextAccessor;
        }
        public override string Name => nameof(DocumentExtractionCommand);

        public override string Description => "Extracts information from the document.";
        protected override async Task ExecuteInternalAsync(WorkflowContext context)
        {
            var blobPath = context.Get<string>("BlobPath");
            var fileName = context.Get<string>("BlobFileName");
            
            DocumentType documentType = context.Get<DocumentType>("DocumentType");
            Boolean needsOcr = context.Get<Boolean>("NeedsOcr");
            Boolean isSplit = context.Get<Boolean>("IsSplit");
            IReadOnlyList<DocumentBatch> splitFiles = new List<DocumentBatch>() ;//context.Get<IReadOnlyList<DocumentBatch>>("SplitFiles");

            Console.WriteLine(splitFiles.ToTable());

            string provider = string.Empty;

            if (documentType == DocumentType.Pdf && !needsOcr)
                provider = "iText";
            else
                provider = "Azure";

            // Build metadata WITH BLOB LOADER CALLBACK
            var metadata = new DocumentMetadata(blobPath, fileName, provider, null);

            // Select strategy
            var strategy = await _strategyFactory.ResolveAsync(metadata, splitFiles);

            // Extract

            int maxDegreeOfParallelism = 4;

            var resultsBag = new ConcurrentBag<PageExtractionResult>();
            string batchPath = $"{blobPath}/splits";

            var documentPagesBag = new ConcurrentBag<DocumentPage>();

            object _logLock = new object(); // ensures clean table output

            /*Console.WriteLine();
            Console.WriteLine("------------------------------------------------------------------------------------------------");
            Console.WriteLine("| File                                 | Pages      | Status        | Bytes      | Time (ms)   |");
            Console.WriteLine("------------------------------------------------------------------------------------------------");*/

            /*Console.WriteLine($"" +
                $"Extracting {splitFiles.Count} files \n " +
                $"{JsonConvert.SerializeObject(splitFiles.Select(x => x.FileName).ToList())}");*/

            /*await Parallel.ForEachAsync(
                splitFiles,
                new ParallelOptions { MaxDegreeOfParallelism = maxDegreeOfParallelism },
                async (batch, ct) =>
                {
                    string fileName = batch.FileName ?? throw new InvalidOperationException("DocumentBatch.FileName is required");
                    int startPage = batch.StartPage;
                    int endPage = batch.EndPage;

                    var sw = Stopwatch.StartNew();
                    long extractedBytes = 0;
                    string status = "OK";

                    try
                    {
                        var metadata1 = new DocumentMetadata(
                            blobPath,
                            fileName,
                            provider,
                            async (path) =>
                            {
                                return await _blobStorageService.DownloadFileAsync(*//*batchPath*//* batch.FileUrl, fileName);
                            }
                        );

                        var result = await strategy.ExtractAsync(metadata1, splitFiles, batch, startPage);

                        foreach (var p in result.DocumentPages)
                            documentPagesBag.Add(p);

                        string batchFileName = $"{fileName}_pages_{startPage}-{endPage}.txt";

                        using (var ms = new MemoryStream(Encoding.UTF8.GetBytes(result.DocumentPagesFullText)))
                        {
                            extractedBytes = ms.Length;
                            await _blobStorageService.UploadFileAsync(*//*batchPath*//* batch.FileUrl, batchFileName, ms);
                        }

                        resultsBag.Add(new PageExtractionResult
                        {
                            StartPageNumber = startPage,
                            EndPageNumber = endPage,
                            FileName = batchFileName,
                            FileUrl = batch.FileUrl,
                            IsFirstPagesExcerpt = batch.IsFirstPagesExcerpt,
                            IsLastPagesExcerpt = batch.IsLastPagesExcerpt
                        });
                    }
                    catch (Exception ex)
                    {
                        status = "ERR: " + ex.Message;
                    }
                    finally
                    {
                        sw.Stop();

                        // -------- TABLE ROW OUTPUT (thread-safe) --------
                        lock (_logLock)
                        {
                            *//*Console.WriteLine(
                                $"| {fileName,-36} | {startPage,3}-{endPage,-3} | {status,-12} | {extractedBytes,10} | {sw.ElapsedMilliseconds,10} |"
                            );*//*
                        }
                    }
                });*/

            try
            {
                var metadata1 = new DocumentMetadata(
                    blobPath,
                    fileName,
                    provider,
                    async (path) =>
                    {
                        return await _blobStorageService.DownloadFileAsync(blobPath /*batch.FileUrl*/, fileName);
                    }
                );

                //var stream = await _blobStorageService.DownloadFileAsync(batchPath /*batch.FileUrl*/, fileName);
                var sw = Stopwatch.StartNew();
                var result = await strategy.ExtractAsync(metadata1, splitFiles, /*batch*/null, /*startPage*/1);
                sw.Stop();
                Console.WriteLine($"PDF extraction took {sw.Elapsed.TotalSeconds} secs for {result.DocumentPages.Count} pages");

                foreach (var p in result.DocumentPages)
                    documentPagesBag.Add(p);

                string batchFileName = $"{fileName}_pages_{1}-{result.DocumentPages.Count}.txt";
                
                long extractedBytes = 0;

                using (var ms = new MemoryStream(Encoding.UTF8.GetBytes(result.DocumentPagesFullText)))
                {
                    extractedBytes = ms.Length;
                    await _blobStorageService.UploadFileAsync(/*batchPath*/ /*batch.FileUrl*/batchPath, batchFileName, ms);
                }

                resultsBag.Add(new PageExtractionResult
                {
                    StartPageNumber = 1,
                    EndPageNumber = 1,
                    FileName = batchFileName,
                    FileUrl = /*batch.FileUrl*/batchPath,
                    IsFirstPagesExcerpt = /*batch.IsFirstPagesExcerpt*/false,
                    IsLastPagesExcerpt = /*batch.IsLastPagesExcerpt*/false
                });
            }
            catch (Exception ex)
            {
                string status = "ERR: " + ex.Message;
            }
            finally
            {
                //sw.Stop();

                // -------- TABLE ROW OUTPUT (thread-safe) --------
                lock (_logLock)
                {
                    /*Console.WriteLine(
                        $"| {fileName,-36} | {startPage,3}-{endPage,-3} | {status,-12} | {extractedBytes,10} | {sw.ElapsedMilliseconds,10} |"
                    );*/
                }
            }

            //Console.WriteLine("------------------------------------------------------------------------------------------------------------------------------------------------------");

            //Console.WriteLine(documentPagesBag.ToTable(15));

            List<DocumentPage> documentPages = documentPagesBag.OrderBy(p => p.PageNumber).ToList();

            var orderedPages = documentPages.OrderBy(p => p.PageNumber).ToList();

            Console.WriteLine($"Extracted total {orderedPages.Count} pages");

            //Console.WriteLine(orderedPages.ToTable(12));

            context.Set("ExtractionResults", resultsBag);
            context.Set("ExtractedPages", orderedPages);

            /*context.Set("ExtractedPages", result.Pages);
            context.Set("DocumentText", result.FullText);*/

            /*_audit.Success("Document extraction completed.");*/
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
    }
    public static class DocumentBatchExtensions
    {
        public static string ToTable(this IReadOnlyList<DocumentBatch> batches)
        {
            if (batches == null || batches.Count == 0)
                return "No split files found.";

            const int col1 = 2; // StartPage
            const int col2 = 3; // EndPage
            const int col3 = 50; // FileName
            const int col4 = 100; // FileName

            var sb = new System.Text.StringBuilder();

            // Header
            sb.AppendLine(
                $"{"StartPage".PadRight(col1)}" +
                $"{"EndPage".PadRight(col2)}" +
                $"{"FileName".PadRight(col3)}" +
                $"{"FileUrl".PadRight(col4)}");

            sb.AppendLine(new string('-', col1 + col2 + col3 + col4));

            // Rows
            foreach (var b in batches)
            {
                sb.AppendLine(
                    $"{b.StartPage.ToString().PadRight(col1)}" +
                    $"{b.EndPage.ToString().PadRight(col2)}" +
                    $"{b.FileName.PadRight(col3)}" +
                    $"{b.FileUrl.Split('/').Last().PadRight(col4)}");
            }

            return sb.ToString();
        }
    }
    public static class DocumentPageExtensions
    {
        public static string ToTable(this IEnumerable<DocumentPage> pages, int textPreviewLength = 15)
        {
            if (pages == null || !pages.Any())
                return "No pages found.";

            const int col1 = 12;  // PageNumber
            int col2 = textPreviewLength + 3; // Text preview (e.g., 15 chars + "...")

            var sb = new System.Text.StringBuilder();

            // Header
            sb.AppendLine(
                $"{"PageNumber".PadRight(col1)}" +
                $"{"TextPreview".PadRight(col2)}"
            );

            sb.AppendLine(new string('-', col1 + col2));

            // Rows
            foreach (var p in pages.OrderBy(x => x.PageNumber))
            {
                var preview = GetPreview(p.Text, textPreviewLength);
                sb.AppendLine(
                    $"{p.PageNumber.ToString().PadRight(col1)}" +
                    $"{preview.PadRight(col2)}"
                );
            }

            return sb.ToString();
        }

        private static string GetPreview(string text, int length)
        {
            if (string.IsNullOrEmpty(text))
                return string.Empty;

            return text.Length <= length
                ? text
                : text.Substring(0, length) + "...";
        }
    }
}

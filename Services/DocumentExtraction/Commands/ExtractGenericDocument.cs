using CS.Base.Domain.DocumentAI.Models;
using CS.Base.Domain.DocumentExtraction;
using CS.Base.Domain.DocumentPreProcessing;
using CS.Base.Domain.Workflow;
using CS.Base.Enums;
using CS.Base.Interfaces.DocumentExtraction;
using CS.Base.Interfaces.Llm;
using CS.Base.Interfaces.Storage;
using CS.Base.Interfaces.Workflow;
using CS.Services.DocumentExtraction.Helpers;
using CS.Services.DocumentExtraction.Services;
using iText.Commons.Utils;
using Newtonsoft.Json;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace CS.Services.DocumentExtraction.Commands
{
    public class ExtractGenericDocument : BaseCommand
    {
        private readonly IExtractionStrategyFactory _strategyFactory;
        private readonly IDocumentExtractionLoggerService _documentExtractionLoggerService;
        private readonly string _saaSTenantId;
        private readonly string _workflowExecutionId;
        private readonly IStorageService _blobStorageService;
        private readonly IAIExecutionContextAccessor _aiContextAccessor;
        private readonly object _logLock = new();
        public ExtractGenericDocument(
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
        public override string Name => nameof(ExtractGenericDocument);

        public override string Description => "Extracts information from the document.";
        protected override async Task ExecuteInternalAsync(WorkflowContext context)
        {
            DocumentType documentType = context.Get<DocumentType>("DocumentType");
            var blobPath = context.Get<string>("BlobPath");
            var fileName = context.Get<string>("BlobFileName");

            Boolean needsOcr = context.Get<Boolean>("NeedsOcr");
            Boolean isSplit = context.Get<Boolean>("IsSplit");

            IReadOnlyList<DocumentBatch> splitFiles = context.Get<IReadOnlyList<DocumentBatch>>("SplitFiles");

            Console.WriteLine($"Extracting: {JsonConvert.SerializeObject(splitFiles.Select(x => x.FileName))}");

            string provider = documentType switch
            {
                DocumentType.Pdf when !needsOcr => "itext"
                , DocumentType.Pdf when needsOcr => "azure"
                , DocumentType.Word => "txt"
                , DocumentType.Text => "txt",
                //_ => "Azure"
            };

            // Build metadata WITH BLOB LOADER CALLBACK
            var metadata = BuildMetadata.Run(blobPath, fileName, provider, null);

            // Select strategy
            var strategy = await _strategyFactory.ResolveAsync(metadata, splitFiles);

            var resultsBag = new ConcurrentBag<PageExtractionResult>();
            var documentPagesBag = new ConcurrentBag<DocumentPage>();

            //object _logLock = new object(); // ensures clean table output

            /* */

            await Parallel.ForEachAsync(splitFiles, new ParallelOptions { MaxDegreeOfParallelism = 4 }, 
                async (batch, ct) =>
                {
                    await ProcessBatchAsync(
                        strategy,
                        batch,
                        blobPath,
                        "auto",
                        documentPagesBag,
                        resultsBag,
                        _logLock);
                });

            /* */

            var orderedPages = documentPagesBag.OrderBy(p => p.PageNumber).ToList();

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
        private async Task ProcessBatchAsync(
    IDocumentExtractionStrategy strategy,
    DocumentBatch batch,
    string blobPath,
    string provider,
    ConcurrentBag<DocumentPage> documentPagesBag,
    ConcurrentBag<PageExtractionResult> resultsBag,
    object logLock)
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
                        return await _blobStorageService.DownloadFileAsync(batch.FileUrl, fileName);
                    }
                );

                var result = await strategy.ExtractAsync(metadata1, null, batch, startPage);

                foreach (var p in result.DocumentPages)
                    documentPagesBag.Add(p);

                string batchFileName = $"{fileName}_pages_{startPage}-{endPage}.txt";

                using (var ms = new MemoryStream(Encoding.UTF8.GetBytes(result.DocumentPagesFullText)))
                {
                    extractedBytes = ms.Length;
                    await _blobStorageService.UploadFileAsync(batch.FileUrl, batchFileName, ms);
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

                lock (logLock)
                {
                    Console.WriteLine($"Extracting {fileName}");
                }
            }
        }
    }
}

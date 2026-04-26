using Azure;
using Azure.AI.DocumentIntelligence;
using CS.Base.Domain.DocumentAI.Models;
using CS.Base.Domain.DocumentExtraction;
using CS.Base.Domain.DocumentPreProcessing;
using CS.Base.Domain.PDF;
using CS.Base.Interfaces.DocumentExtraction;
using CS.Base.Interfaces.Pdf;
using CS.Base.Interfaces.Storage;
using CS.Base.Utilities;
using CS.Infra.AzureDocIntel;
using CS.Infra.AzureStorage.Services;
using CS.Services.PDF.Services;
using iText.Kernel.Geom;
using iText.Kernel.Pdf;
using iText.Kernel.Pdf.Canvas.Parser;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using DocumentExtractionResult = CS.Base.Domain.DocumentExtraction.DocumentExtractionResult;
using DocumentPage = CS.Base.Domain.DocumentAI.Models.DocumentPage;

namespace CS.Services.DocumentExtraction.Strategy
{
    public class AzureDocumentIntelExtractionStrategy : IDocumentExtractionStrategy
    {
        private readonly DocIntelRestClient _docIntelRestClient;
        private readonly ADIWrapper _aDIWrapper;
        private readonly IStorageService _blobStorageService;
        private readonly IPdfService _pdfService;
        private readonly IProgress<DocumentExtractionProgress>? _progress;
        private List<PageExtractionResult> _pagesMetadata = new List<PageExtractionResult>();

        private const int MaxBatchSize = 500;
        private const int MaxParallelBatches = 4;   // configurable for Azure DI throttling

        public AzureDocumentIntelExtractionStrategy(ADIWrapper aDIWrapper, IPdfService pdfService, IStorageService blobStorageService, DocIntelRestClient docIntelRestClient, IProgress<DocumentExtractionProgress>? progress = null)
        {
            _docIntelRestClient = docIntelRestClient;
            _blobStorageService = blobStorageService;
            _aDIWrapper = aDIWrapper;
            _pdfService = pdfService;
            _progress = progress;
        }
        public async Task<DocumentExtractionResult> ExtractAsync(
            DocumentMetadata meta, IReadOnlyList<DocumentBatch> splitFiles, DocumentBatch file, int startPage)
        {
            if (meta == null) throw new ArgumentNullException(nameof(meta));

            // Step 1: Generate SAS URI for the existing uploaded blob
            /*var blobSasUri =
                await _blobStorageService.GetPublicFileUrlAsync(
                    $"{meta.BlobPath}/splits", meta.FileName, TimeSpan.FromMinutes(30));*/

            // ---------------------------
            // 3. Retry until SAS is created
            // ---------------------------

            string? blobSasUri = await RetryPolicy.ExecuteWithRetryAsync(
                async () => await _blobStorageService.GetPublicFileUrlAsync(
                    $"{meta.BlobPath}", meta.FileName, TimeSpan.FromMinutes(30)),
                shouldRetry: url => string.IsNullOrWhiteSpace(url),
                maxRetries: 10,
                initialDelayMs: 500  // exponential backoff will apply
            );

            if (string.IsNullOrWhiteSpace(blobSasUri))
                throw new InvalidOperationException("Failed to generate SAS URL for blob.");

            /*if (blobSasUri == null)
                throw new InvalidOperationException("Failed to generate SAS URL for blob.");*/

            // 1️ Extract text per page
            var pageTexts = await _aDIWrapper.ExtractTextByPageFromPdfUrlAsync(new Uri(blobSasUri), "prebuilt-layout", startPage);

            var pages = new List<(string Text, int PageNumber)>();

            // Prepare result container
            var result = new DocumentExtractionResult();

            // 2 Loop through each page
            int index = 0;
            foreach (var page in pageTexts)
            {
                index++;

                result.DocumentPages.Add(new DocumentPage
                {
                    PageNumber = page.PageNumber,
                    Text = page.Text
                });

                pages.Add((page.Text, page.PageNumber));
            }
            //Console.WriteLine($"Created {pages.Count} pages");
            return result;
        }
    }
}

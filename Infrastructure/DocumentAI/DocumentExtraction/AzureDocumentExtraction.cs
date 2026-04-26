using CS.Base.Domain.DocumentAI.Interfaces;
using CS.Infra.AzureStorage.Services;
using Azure.AI.FormRecognizer.DocumentAnalysis;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Azure.Storage.Blobs;
using Azure.Storage.Sas;
using Azure;
using CS.Base.Domain.DocumentAI.Models;
using CS.Base.Interfaces.Storage;

namespace CS.Infra.AzureAI.DocumentExtraction
{
    public class AzureDocumentExtraction : IDocumentExtractionService
    {
        private readonly IStorageService _blobStorageService;
        private readonly DocumentAnalysisClient _formRecognizerClient;

        public AzureDocumentExtraction(IStorageService blobStorageService, DocumentAnalysisClient formRecognizerClient)
        {
            _blobStorageService = blobStorageService;
            _formRecognizerClient = formRecognizerClient;
        }

        public async Task<DocumentExtractionResult> ExtractTextFromBlobAsync(
            string path, string fileName,
            CancellationToken cancellationToken = default)
        {
            // Step 1: Generate SAS URI for the existing uploaded blob
            var blobSasUri = await _blobStorageService.GetPublicFileUrlAsync(path, fileName, TimeSpan.FromMinutes(30));
            if (blobSasUri == null)
                throw new InvalidOperationException("Failed to generate SAS URL for blob.");


            // Step 2: Analyze with Form Recognizer using SAS URI
            var operation = await _formRecognizerClient.AnalyzeDocumentFromUriAsync(
                WaitUntil.Completed, "prebuilt-read", new Uri(blobSasUri));
            var result = operation.Value;

            /* Issue with below code:
             * Combining all the text into a single StringBuilder, which loses the page number 
             * context needed for Pinecone metadata like pageNumber.
             */
            /*var extractedText = new StringBuilder();
            foreach (var page in result.Pages)
            {
                foreach (var line in page.Lines)
                {
                    extractedText.AppendLine(line.Content);
                }
            }*/

            // Capture Page-Level Data
            /*var pages = new List<(string Text, int PageNumber)>();

            foreach (var page in result.Pages)
            {
                var pageText = new StringBuilder();

                foreach (var line in page.Lines)
                {
                    pageText.AppendLine(line.Content);
                }

                pages.Add((pageText.ToString(), page.PageNumber));
            }

            var extractedText = string.Join("\n\n", pages.Select(p => p.Text));*/

            // Capture Page-Level Data if available
            var pages = new List<(string Text, int PageNumber)>();

            if (result.Pages != null && result.Pages.Count > 0)
            {
                foreach (var page in result.Pages)
                {
                    string pageText;

                    if (page.Lines != null && page.Lines.Count > 0)
                    {
                        // Case 1: Use Lines
                        pageText = string.Join(Environment.NewLine, page.Lines.Select(l => l.Content));
                    }
                    /*else if (page.Paragraphs != null && page.Paragraphs.Count > 0)
                    {
                        // Case 2: Use Paragraphs
                        pageText = string.Join(Environment.NewLine, page.Paragraphs.Select(p => p.Content));
                    }*/
                    else if (page.Words != null && page.Words.Count > 0)
                    {
                        // Case 3: Join words when no lines/paragraphs
                        pageText = string.Join(" ", page.Words.Select(w => w.Content));
                    }
                    else
                    {
                        // Case 4: Fall back to overall Content
                        pageText = result.Content ?? string.Empty;
                    }

                    pages.Add((pageText, page.PageNumber));
                }
            }

            // If no page-wise data, fall back to Content
            string extractedText;
            if (pages.Any())
            {
                extractedText = string.Join("\n\n", pages.Select(p => p.Text));
            }
            else
            {
                extractedText = result.Content ?? string.Empty;
            }

            /*return new DocumentExtractionResult
            {
                DocumentId = Guid.NewGuid(),
                FileName = fileName,
                BlobName = $"{path}/{fileName}".Replace("\\", "/"),
                Pages = pages.Select(p => new Base.Domain.DocumentAI.Models.DocumentPage
                {
                    PageNumber = p.PageNumber,
                    Text = p.Text
                }).ToList(),
                ExtractedText = extractedText.ToString(),
                CreatedOn = DateTime.UtcNow
            };*/

            // Build final result

            if (pages.Any())
            {
                return new DocumentExtractionResult
                {
                    DocumentId = Guid.NewGuid(),
                    FileName = fileName,
                    BlobName = $"{path}/{fileName}".Replace("\\", "/"),
                    Pages = pages.Select(p => new Base.Domain.DocumentAI.Models.DocumentPage
                    {
                        PageNumber = p.PageNumber,
                        Text = p.Text
                    }).ToList(),
                    ExtractedText = extractedText,
                    CreatedOn = DateTime.UtcNow
                };
            }
            else
            {
                return new DocumentExtractionResult
                {
                    DocumentId = Guid.NewGuid(),
                    FileName = fileName,
                    BlobName = $"{path}/{fileName}".Replace("\\", "/"),
                    Pages = new List<Base.Domain.DocumentAI.Models.DocumentPage>(),
                    ExtractedText = extractedText,
                    CreatedOn = DateTime.UtcNow
                };
            }
        }
    }
}

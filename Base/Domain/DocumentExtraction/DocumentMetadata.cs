using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.DocumentExtraction
{
    public class DocumentMetadata
    {
        public string BlobPath { get; }
        public string FileName { get; }
        public string Provider { get; } // e.g., "auto", "itext", "azure", "openxml"

        // Optional metadata
        public string? ContentType { get; set; }   // "application/pdf", "application/vnd.openxmlformats-officedocument.wordprocessingml.document"
        public long FileSize { get; set; }

        public bool NeedsOcr { get; set; }
        public int TotalPages { get; set; }
        public int TotalBatches { get; set; }
        public List<PageExtractionResult> Splits { get; set; } = new();

        // Blob loader dependency (injected at runtime)
        public Func<string, Task<Stream>> BlobLoader { get; }

        public DocumentMetadata(
            string blobPath,
            string fileName,
            string provider,
            Func<string, Task<Stream>> blobLoader)
        {
            BlobPath = blobPath;
            FileName = fileName;
            Provider = provider;
            BlobLoader = blobLoader;
        }

        /// <summary>
        /// Loads the document as a stream using the BlobLoader registered in DI.
        /// </summary>
        public Task<Stream> LoadStreamAsync() => BlobLoader(BlobPath);

        // ------------------------------------------------------------
        // Convenience checks for strategy selection
        // ------------------------------------------------------------
        public bool IsPdf =>
            FileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase);

        public bool IsDocx =>
            FileName.EndsWith(".docx", StringComparison.OrdinalIgnoreCase);

        public bool IsWord =>
            FileName.EndsWith(".docx", StringComparison.OrdinalIgnoreCase) ||
            FileName.EndsWith(".doc", StringComparison.OrdinalIgnoreCase);

        public bool IsImage =>
            FileName.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ||
            FileName.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) ||
            FileName.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase) ||
            FileName.EndsWith(".tiff", StringComparison.OrdinalIgnoreCase);

        public bool IsTxt =>
            FileName.EndsWith(".txt", StringComparison.OrdinalIgnoreCase);
    }
}

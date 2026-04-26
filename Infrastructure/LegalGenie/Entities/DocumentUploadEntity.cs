using CS.Infrastructure.AzureTableStorage.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Infra.LegalGenie.Entities
{
    public class DocumentUploadEntity : BaseTableEntity
    {
        public string TenantId { get; set; } = default!;
        public string UploadedBy { get; set; } = default!; // Usually email or user ID
        public string FileUrl { get; set; } = default!;    // Blob Storage URL or path
        public string FileName { get; set; } = default!;
        public string ContentType { get; set; } = "application/pdf";

        public string? ExternalCorrelationId { get; set; } // Optional: for tracking from UI/client
        public DateTime SubmittedAtUtc { get; set; } = DateTime.UtcNow;
    }
}

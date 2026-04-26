using CS.Base.Enums;
using CS.Base.Utilities;
using CS.Infrastructure.AzureTableStorage.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.AzureTableStorage.Entities
{
    public class GenericDocumentEntity : BaseTableEntity
    {
        // ===== Identity =====
        public string PublicId { get; set; } = default!;

        // ===== File Metadata =====
        public string FileName { get; set; }
        public string StoragePath { get; set; } = default!;
        public string StorageProvider { get; set; } = "AzureBlob";
        public long FileSizeBytes { get; set; }
        public string MimeType { get; set; } = default!; // actual MIME
        public DocumentContentFormat ContentFormat { get; set; }
        public string FileHash { get; set; } = default!; // SHA256

        // ===== Categorization =====
        public string DocumentCategory { get; set; } = default!;
        public string DocumentType { get; set; } = default!;
        // e.g. Petition, Judgment, Agreement, ClaimForm


        // ===== Versioning =====
        public string CurrentVersionId { get; set; } = default!;
        public int VersionCount { get; set; }

        // ===== Processing Status =====
        public DocumentProcessingStatus ProcessingStatus { get; set; }
        public DateTime? LastParsedAtUtc { get; set; }
        public DateTime? LastIndexedAtUtc { get; set; }
        public string? LastErrorMessage { get; set; }


        // ===== Soft Delete =====
        public bool IsDeleted { get; set; }

        public bool IsParsed { get; set; }
        public bool IsIndexed { get; set; }

        public static GenericDocumentEntity CreateNew(string saaSTenantId, string fileName, string storagePath, string uploadedBy)
        {
            var publicId = PublicIdGenerator.GenerateWithTimestamp("GDC");

            var entity = new GenericDocumentEntity
            {
                PublicId = publicId,
                FileName = fileName,
                StoragePath = storagePath,
                CreatedBy = uploadedBy,
                CreatedOn = DateTime.UtcNow
            };

            entity.SetGeneratedKeysWithPublicId(partitionKey: saaSTenantId, publicId: publicId);

            return entity;
        }
    }
}

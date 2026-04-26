using CS.Base.Enums;
using DocumentAnalysis.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DocumentAnalysis.Services
{
    public class FileTypeDetector : IFileTypeDetector
    {
        public DocumentType Detect(string fileName, string? contentType = null)
        {
            if (string.IsNullOrWhiteSpace(fileName))
                return DocumentType.Unknown;

            var ext = Path.GetExtension(fileName).ToLowerInvariant();

            // Primary extension-based detection
            var type = DetectByExtension(ext);
            if (type != DocumentType.Unknown)
                return type;

            // Optional: Fallback to content-type
            if (!string.IsNullOrWhiteSpace(contentType))
            {
                return DetectByContentType(contentType);
            }

            return DocumentType.Unknown;
        }

        // -------------------------------------------------------
        // Helpers
        // -------------------------------------------------------

        private DocumentType DetectByExtension(string ext)
        {
            return ext switch
            {
                ".pdf" => DocumentType.Pdf,

                ".doc" => DocumentType.Word,
                ".docx" => DocumentType.Word,

                ".jpg" => DocumentType.Image,
                ".jpeg" => DocumentType.Image,
                ".png" => DocumentType.Image,
                ".tif" => DocumentType.Image,
                ".tiff" => DocumentType.Image,
                ".bmp" => DocumentType.Image,
                ".webp" => DocumentType.Image,

                ".txt" => DocumentType.Text,

                ".xls" => DocumentType.Excel,
                ".xlsx" => DocumentType.Excel,

                ".ppt" => DocumentType.PowerPoint,
                ".pptx" => DocumentType.PowerPoint,

                ".eml" => DocumentType.Email,
                ".msg" => DocumentType.Email,

                _ => DocumentType.Unknown
            };
        }

        private DocumentType DetectByContentType(string contentType)
        {
            contentType = contentType.ToLowerInvariant();

            if (contentType.Contains("pdf"))
                return DocumentType.Pdf;

            if (contentType.Contains("msword") || contentType.Contains("wordprocessingml"))
                return DocumentType.Word;

            if (contentType.Contains("image"))
                return DocumentType.Image;

            if (contentType.Contains("plain"))
                return DocumentType.Text;

            if (contentType.Contains("spreadsheet") ||
                contentType.Contains("excel") ||
                contentType.Contains("sheet"))
                return DocumentType.Excel;

            if (contentType.Contains("presentation"))
                return DocumentType.PowerPoint;

            if (contentType.Contains("message") || contentType.Contains("rfc822"))
                return DocumentType.Email;

            return DocumentType.Unknown;
        }

        // -------------------------------------------------------
        // Interface helpers (bool checks)
        // -------------------------------------------------------

        public bool IsImage(string fileName)
            => Detect(fileName) == DocumentType.Image;

        public bool IsPdf(string fileName)
            => Detect(fileName) == DocumentType.Pdf;

        public bool IsWord(string fileName)
            => Detect(fileName) == DocumentType.Word;

        public bool IsSupported(string fileName)
        {
            var type = Detect(fileName);
            return type != DocumentType.Unknown;
        }
    }
}

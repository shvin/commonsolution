using CS.Base.Domain.DocumentAI.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.DocumentExtraction.Helpers
{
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

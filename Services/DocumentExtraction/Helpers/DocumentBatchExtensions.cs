using CS.Base.Domain.DocumentPreProcessing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.DocumentExtraction.Helpers
{
    public static class DocumentBatchExtensions
    {
        public static string ToTable(this IReadOnlyList<DocumentBatch> batches)
        {
            if (batches == null || batches.Count == 0)
                return "No split files found.";

            const int col1 = 12; // StartPage
            const int col2 = 12; // EndPage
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
                    $"{b.FileUrl.PadRight(col4)}");
            }

            return sb.ToString();
        }
    }
}

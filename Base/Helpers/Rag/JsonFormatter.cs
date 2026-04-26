using System.Text.Json;
using System.Text;
using System.Linq;
using CS.Base.Domain.DocumentAI.Models;

namespace CS.Base.Helpers.Rag
{
    public static class JsonFormatter
    {
        public static string ToGroupedJson(IEnumerable<RetrievedChunk> chunks)
        {
            var grouped = chunks
                .GroupBy(c => new { c.FileName, c.PageNumber })
                .OrderBy(g => g.Key.FileName)
                .ThenBy(g => g.Key.PageNumber)
                .Select(g => new
                {
                    fileName = g.Key.FileName,
                    pageNumber = g.Key.PageNumber,
                    matches = g
                        .OrderByDescending(m => m.Score)
                        .Select(m => new
                        {
                            score = Math.Round(m.Score, 3),
                            text = m.Text.Length > 300 ? m.Text[..300] + "..." : m.Text
                        })
                        .ToList()
                });

            return JsonSerializer.Serialize(grouped, new JsonSerializerOptions
            {
                WriteIndented = true
            });
        }
    }
}

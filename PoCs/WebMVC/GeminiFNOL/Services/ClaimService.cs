using GeminiFNOL.Models;
using System.Text;
using System.Text.Json;

namespace GeminiFNOL.Services
{
    public class ClaimService
    {
        // "Database"
        private readonly List<ClaimRecord> _db = new List<ClaimRecord>();
        private readonly string _apiKey;

        public ClaimService(IConfiguration config)
        {
            _apiKey = config["Gemini:ApiKey"]; // Add to appsettings.json
        }

        public List<ClaimRecord> GetAll() => _db.OrderByDescending(x => x.Timestamp).ToList();

        public ClaimRecord GetById(string id) => _db.FirstOrDefault(x => x.Id == id);

        public async Task<ClaimRecord> ProcessClaimAsync(IFormFile file)
        {
            // 1. Convert Image to Base64
            string base64Image;
            using (var ms = new MemoryStream())
            {
                await file.CopyToAsync(ms);
                base64Image = Convert.ToBase64String(ms.ToArray());
            }

            // 2. Call Gemini API
            var result = await CallGeminiApi(base64Image, file.ContentType);

            // 3. Save to "Database"
            _db.Add(result);

            return result;
        }

        private async Task<ClaimRecord> CallGeminiApi(string base64, string mimeType)
        {
            // Prompt Engineering
            var prompt = @"
                Act as a Senior Claims Adjuster. Analyze this FNOL image.
                Return purely JSON with this structure (no markdown):
                {
                    ""policyNumber"": ""string"",
                    ""claimantName"": ""string"",
                    ""incidentDate"": ""string"",
                    ""estimatedLoss"": ""string"",
                    ""incidentDescription"": ""string"",
                    ""riskLevel"": ""LOW"" or ""HIGH"",
                    ""confidenceScore"": 0-100,
                    ""riskFactors"": [""string"", ""string""],
                    ""reasoning"": ""string""
                }";

            var requestBody = new
            {
                contents = new[]
                {
                    new {
                        parts = new object[]
                        {
                            new { text = prompt },
                            new { inline_data = new { mime_type = mimeType, data = base64 } }
                        }
                    }
                }
            };

            using var client = new HttpClient();
            var jsonContent = new StringContent(JsonSerializer.Serialize(requestBody), Encoding.UTF8, "application/json");
            var response = await client.PostAsync($"https://generativelanguage.googleapis.com/v1beta/models/gemini-2.5-flash:generateContent?key={_apiKey}", jsonContent);

            if (!response.IsSuccessStatusCode) throw new Exception("AI API Failed");

            var jsonResponse = await response.Content.ReadAsStringAsync();

            // Minimal parsing logic to extract the JSON string from Gemini's nested response
            using var doc = JsonDocument.Parse(jsonResponse);
            var text = doc.RootElement.GetProperty("candidates")[0].GetProperty("content").GetProperty("parts")[0].GetProperty("text").GetString();

            // Clean Markdown code fences if present
            text = text.Replace("```json", "").Replace("```", "").Trim();

            var record = JsonSerializer.Deserialize<ClaimRecord>(text, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            // Set server-side defaults
            record.Id = Guid.NewGuid().ToString();
            record.Timestamp = DateTime.Now;
            record.Status = record.RiskLevel == "LOW" ? "Verified" : "Flagged";

            return record;
        }
    }
}

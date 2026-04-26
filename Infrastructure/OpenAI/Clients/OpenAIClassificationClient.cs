using CS.Base.Domain.ClassificationAI;
using CS.Base.Interfaces.Llm;
using CS.Base.Interfaces.OpenAI;
using CS.Base.Settings;
using CS.Infra.OpenAI.Helpers;
using CS.Infra.OpenAI.Interfaces;
using CS.Infra.OpenAI.Models;
using CS.Infra.OpenAI.Prompts;
using CS.Infrastructure.Http.Interfaces;
using Microsoft.Extensions.Options;
using Microsoft.Graph.Models;
using Microsoft.Graph.Models.Security;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace CS.Infra.OpenAI.Clients
{
    public class OpenAIClassificationClient : OpenAIClientBase, IOpenAIClassificationClient
    {
        public OpenAIClassificationClient(ICSHttpClient csHttpClient, IOptions<OpenAISettings> options, IAIExecutionContextAccessor aiContext, IOpenAIUsageTracker OAIUsageTracker)
            : base(csHttpClient, options, aiContext, OAIUsageTracker) { }

        public async Task<DocumentClassificationResult> ClassifyDocumentAsync_OLD(string documentText)
        {
            // Estimate token limit (roughly 4 chars/token)
            int maxTokens = 5000;
            if (documentText.Length > maxTokens * 4)
            {
                documentText = documentText.Substring(0, maxTokens * 4);
            }

            // Embed the document text into the prompt
            string promptWithDocument = DocumentClassificationPrompt.Prompt.Replace("[DOCUMENT_TEXT]", documentText);

            var payload = new
            {
                model = "gpt-4o", // ensure model supports function calling
                messages = new[]
                {
                    new { role = "system", content = "You are a helpful assistant in the classification of documents." },
                    new { role = "user", content = promptWithDocument }
                },
                functions = new[]
                {
                    new
                    {
                        name = "classify_document",
                        description = "Classify a document and provide classification, type, confidence score, and a short explanation.",
                        parameters = new
                        {
                            type = "object",
                            properties = new
                            {
                                classification = new
                                {
                                    type = "string",
                                    description = "The classification of the document. It MUST ONLY be either or Court OR Non-Court."
                                },
                                type = new
                                {
                                    type = "string",
                                    description = "The document type (e.g., Contract, Business, Invoice)."
                                },
                                confidence_score = new
                                {
                                    type = "number",
                                    description = "The confidence score from 0.0 to 1.0."
                                },
                                explanation = new
                                {
                                    type = "string",
                                    description = "A short explanation describing why the document was classified this way."
                                }
                            },
                            required = new[] { "classification", "type", "confidence_score", "explanation" }
                        }
                    }
                },
                function_call = new
                {
                    name = "classify_document"
                },
                temperature = 0.2
            };

            string rawJson = await PostOpenAIAsync("chat/completions", payload);

            var classificationResponse = OpenAIResponseParser.ParseClassificationResponse(rawJson);

            return new DocumentClassificationResult
            {
                Classification = classificationResponse.Classification,
                Type = classificationResponse.Type,
                ConfidenceScore = classificationResponse.ConfidenceScore,
                Explanation = classificationResponse.Explanation
            };
        }
        public async Task<DocumentClassificationResult> ClassifyDocumentAsync(string documentText)
        {
            // ✅ Token guard (~4 chars per token)
            int maxTokens = 5000;
            if (documentText.Length > maxTokens * 4)
            {
                documentText = documentText.Substring(0, maxTokens * 4);
            }

            // ✅ 1. Load taxonomy from file (cache this in real app)
            var taxonomy = LoadTaxonomy();

            //string promptWithDocument = DocumentClassificationPrompt.Prompt.Replace("[DOCUMENT_TEXT]", documentText);

            // ✅ 2. Build dynamic prompt
            var promptBuilder = new PromptBuilder(taxonomy);
            string promptWithDocument = promptBuilder.Build(documentText);

            var payload = new
            {
                model = "gpt-4o",
                messages = new[]
                {
                    new
                    {
                        role = "system",
                        content = "You are a precise Legal Document Classification Engine. Always call the function with correct structured output."
                    },
                    new { role = "user", content = promptWithDocument }
                },
                functions = new[]
                {
                    new
                    {
                        name = "classify_document",
                        description = "Classify a legal document into category, subtype, and determine legal relevance.",
                        parameters = new
                        {
                            type = "object",
                            properties = new
                            {
                                category = new
                                {
                                    type = "string",
                                    description = "One of: CONTRACT, COURT_DOCUMENT, CORPORATE, FINANCIAL, EVIDENCE, INTELLECTUAL_PROPERTY, PERSONAL, OTHER"
                                },
                                subtype = new
                                {
                                    type = "string",
                                    description = "Specific document type (e.g., NDA, Invoice, Petition, Resume). Return UNKNOWN if unclear."
                                },
                                confidence = new
                                {
                                    type = "number",
                                    description = "Confidence score between 0 and 1"
                                },
                                isLegalDocument = new
                                {
                                    type = "boolean",
                                    description = "True if the document has legal significance, false otherwise"
                                },
                                reasoning = new
                                {
                                    type = "string",
                                    description = "Short explanation (1-2 sentences) based on observable signals"
                                }
                            },
                            required = new[] { "category", "subtype", "confidence", "isLegalDocument", "reasoning" }
                        }
                    }
                },
                function_call = new
                {
                    name = "classify_document"
                },
                temperature = 0.1 // lower = more deterministic
            };

            string rawJson = await PostOpenAIAsync("chat/completions", payload);

            var result = OpenAIResponseParser.ParseResponse<DocumentClassificationResult>(rawJson);

            return result;
        }
        private DocumentTaxonomyConfig LoadTaxonomy()
        {
            var filePath = Path.Combine(AppContext.BaseDirectory, "data", "taxonomy.json");

            if (!File.Exists(filePath))
                throw new FileNotFoundException("Taxonomy file not found", filePath);

            var json = File.ReadAllText(filePath);

            return JsonSerializer.Deserialize<DocumentTaxonomyConfig>(json,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        }
        public class PromptBuilder
        {
            private readonly DocumentTaxonomyConfig _config;

            public PromptBuilder(DocumentTaxonomyConfig config)
            {
                _config = config;
            }

            public string Build(string documentText)
            {
                var categoriesSection = BuildCategories();
                var subtypesSection = BuildSubtypes();

                var prompt = DocumentClassificationPrompt.Prompt
                    .Replace("[VALID_CATEGORIES]", categoriesSection)
                    .Replace("[KNOWN_SUBTYPES]", subtypesSection)
                    .Replace("[DOCUMENT_TEXT]", documentText);

                return prompt;
            }

            private string BuildCategories()
            {
                var lines = _config.DocumentTaxonomy.Select((c, index) =>
                    $"{index + 1}. {c.Name} {c.Icon} – {c.Description}");

                return string.Join("\n", lines);
            }

            private string BuildSubtypes()
            {
                var lines = new List<string>();

                foreach (var category in _config.DocumentTaxonomy)
                {
                    if (category.Examples == null || !category.Examples.Any())
                        continue;

                    lines.Add($"{category.Name}:");

                    foreach (var example in category.Examples.Take(5)) // limit
                    {
                        lines.Add($"- {example}");
                    }

                    lines.Add(""); // spacing
                }

                return string.Join("\n", lines);
            }
        }
    }
}

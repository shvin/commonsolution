using CS.Base.Domain.Claim;
using CS.Base.Interfaces.Llm;
using CS.Base.Interfaces.OpenAI;
using CS.Base.Settings;
using CS.Infra.OpenAI.Helpers;
using CS.Infra.OpenAI.Interfaces;
using CS.Infra.OpenAI.Models;
using CS.Infrastructure.Http.Interfaces;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Infra.OpenAI.Clients
{
    public class OpenAIExtractEstimateClient : OpenAIClientBase, IOpenAIExtractEstimateClient
    {
        public OpenAIExtractEstimateClient(ICSHttpClient csHttpClient, IOptions<OpenAISettings> options, IAIExecutionContextAccessor aiContext, IOpenAIUsageTracker OAIUsageTracker)
            : base(csHttpClient, options, aiContext, OAIUsageTracker) { }
        public async Task<ExtractedEstimate> ExtractEstimateFromDocumentTextAsync(string documentText)
        {
            var payload = new
            {
                model = "gpt-4o", // ensure model supports function calling
                messages = new[]
                {
                    new
                    {
                        role = "system",
                        content = "You are a property insurance estimate reviewer. Given the raw text of an insurance estimate document, extract all line items for Main Level and Living Room/Kitchen Section. Identify:\n\n" +
                                  "1. Level Name (e.g., 'Main Level', 'Level 1')\n" +
                                  "2. Section Name (e.g., 'Living Room/Kitchen', 'Bathroom')\n" +
                                  "3. All line items within that section.\n\n" +
                                  "For each line item, extract the following details:\n" +
                                  "- Category (CAT)\n" +
                                  "- Selector (SEL)\n" +
                                  "- Calculation Factor (CALC)\n" +
                                  "- Description (ACT_DESC)\n" +
                                  "- Quantity (QTY)\n" +
                                  "- Remove Cost (REMOVE)\n" +
                                  "- Replace Cost (REPLACE)\n" +
                                  "- Tax (TAX)\n" +
                                  "- Overhead and Profit (O&P)\n" +
                                  "- Total Cost (TOTAL)\n" +
                                  "- Page Number (if available)\n\n" +
                                  "✅ Respect the hierarchy of the document structure:\n" +
                                  "  - A Level contains Sections.\n" +
                                  "  - Each Section contains multiple line items.\n" +
                                  "✅ Keep each section’s items grouped together.\n" +
                                  "✅ If a line item spans multiple pages, indicate the starting page of that item.\n" +
                                  "✅ Ignore summary pages and aggregate totals; only extract detailed line items with the fields specified.\n\n" +
                                  "Please parse the text carefully and ensure the correct sectioning and accurate extraction of line items.\n\n" +
                                  "Return the extracted data as a structured JSON array as described."
                    },
                    new
                    {
                        role = "user",
                        content = documentText
                    }
                },
                functions = new[]
    {
        new
        {
            name = "populate_property_estimate",
            description = "Populate the structured JSON object from the provided property insurance estimate text.",
            parameters = new
            {
                type = "object",
                properties = new Dictionary<string, object>
                {
                    ["estimate"] = new
                    {
                        type = "array",
                        description = "An array of extracted Levels, each containing Sections and line items.",
                        items = new
                        {
                            type = "object",
                            properties = new Dictionary<string, object>
                            {
                                ["level"] = new { type = "string", description = "The Level name (e.g., 'Main Level')." },
                                ["section"] = new { type = "string", description = "The Section name (e.g., 'Living Room/Kitchen')." },
                                ["page"] = new { type = "integer", description = "The page number where the section starts." },
                                ["line_items"] = new
                                {
                                    type = "array",
                                    description = "The extracted line items within this section.",
                                    items = new
                                    {
                                        type = "object",
                                        properties = new Dictionary<string, object>
                                        {
                                            ["CAT"] = new { type = "string", description = "Category" },
                                            ["SEL"] = new { type = "string", description = "Selector" },
                                            ["CALC"] = new { type = "string", description = "Calculation Factor" },
                                            ["ACT_DESC"] = new { type = "string", description = "Description" },
                                            ["QTY"] = new { type = "string", description = "Quantity" },
                                            ["REMOVE"] = new { type = "string", description = "Remove Cost" },
                                            ["REPLACE"] = new { type = "string", description = "Replace Cost" },
                                            ["TAX"] = new { type = "string", description = "Tax" },
                                            ["OP"] = new { type = "string", description = "Overhead and Profit" },
                                            ["TOTAL"] = new { type = "string", description = "Total Cost" }
                                        },
                                        required = new[]
                                        {
                                            "CAT", "SEL", "CALC", "ACT_DESC", "QTY", "REMOVE", "REPLACE", "TAX", "OP", "TOTAL"
                                        }
                                    }
                                }
                            },
                            required = new[] { "level", "section", "page", "line_items" }
                        }
                    }
                },
                required = new[] { "estimate" }
            }
        }
    },
                function_call = new
                {
                    name = "populate_property_estimate"
                },
                temperature = 0.2
            };

            string rawJson = await PostOpenAIAsync("chat/completions", payload);

            var extractCaseResponse = OpenAIResponseParser.ParseExtractEstimateResponse(rawJson);

            return extractCaseResponse;
        }
        private static object CreateProperty(string description)
        {
            return new
            {
                type = "object",
                description,
                properties = new Dictionary<string, object>
                {
                    ["value"] = new
                    {
                        type = "string",
                        description = "Extracted value for this field."
                    },
                    ["notes"] = new
                    {
                        type = "string",
                        description = "Explanation of where and how this field was extracted from the text."
                    }
                }
            };
        }

        private static object CreateDateProperty(string description)
        {
            return new
            {
                type = "object",
                description,
                properties = new Dictionary<string, object>
                {
                    ["value"] = new
                    {
                        type = "string",
                        format = "date",
                        description = "The date in 'yyyy-mm-dd' format."
                    },
                    ["notes"] = new
                    {
                        type = "string",
                        description = "Explanation of where and how this date was extracted from the text."
                    }
                }
            };
        }

        private static object CreateNumberProperty(string description)
        {
            return new
            {
                type = "object",
                description,
                properties = new Dictionary<string, object>
                {
                    ["value"] = new
                    {
                        type = "number",
                        description = "Extracted numeric value."
                    },
                    ["notes"] = new
                    {
                        type = "string",
                        description = "Explanation of where and how this value was extracted from the text."
                    }
                }
            };
        }
    }
}

using CS.Base.Domain.Claim;
using CS.Base.Interfaces.Llm;
using CS.Base.Interfaces.OpenAI;
using CS.Base.Settings;
using CS.Infra.OpenAI.Clients;
using CS.Infra.OpenAI.Interfaces;
using CS.Infrastructure.Http.Interfaces;
using CS.Services.ClaimsGenie.Interfaces;
using CS.Services.ClaimsGenie.Models;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using JsonSerializer = System.Text.Json.JsonSerializer;

namespace CS.Services.ClaimsGenie.Services
{
    public class OpenAIValidateEstimateClient : OpenAIClientBase, IOpenAIValidateEstimateClient
    {
        public OpenAIValidateEstimateClient(ICSHttpClient csHttpClient, IOptions<OpenAISettings> options, IAIExecutionContextAccessor aiContext, IOpenAIUsageTracker OAIUsageTracker)
            : base(csHttpClient, options, aiContext, OAIUsageTracker) { }

        public async Task<ExtractedValidationResult> ValidateEstimateAgainstGuidelinesAsync(FlattenedLineItem invLineItem, string estimationGuidelines)
        {
            var payload = new
            {
                model = "gpt-4o", // ensure model supports function calling
                messages = new[]
                {
                    new
                    {
                        role = "system",
                        content = "You are a property insurance estimate reviewer. Given a specific line item and the property estimation guidelines, validate whether the estimate complies with those guidelines.\n\n" +
                      "You must return your evaluation in the following structured format:\n\n" +
                      "{\n" +
                      "  \"validation_points\": [\n" +
                      "    {\n" +
                      "      \"point\": \"Bid Items\",\n" +
                      "      \"status\": \"✅ Compliant\",\n" +
                      "      \"notes\": \"...\"\n" +
                      "    },\n" +
                      "    {\n" +
                      "      \"point\": \"O&P Application\",\n" +
                      "      \"status\": \"✅ Compliant\",\n" +
                      "      \"notes\": \"...\"\n" +
                      "    },\n" +
                      "    ...\n" +
                      "  ],\n" +
                      "  \"summary_conclusion\": \"The summary text here\",\n" +
                      "  \"recommendation\": \"The recommendation text here\",\n" +
                      "  \"guideline_reference\": \"The snippet of guideline that was used for validation\",\n" +
                      "  \"final_verdict\": \"The final verdict here\"\n" +
                      "}\n\n" +
                      "📌 The `final_verdict` must be one of: Compliant, Minor Deviations, Need Manual Review, Non-Compliant. Do not include emoji icons like ✅ or ❌ in the status.\n" +
                      "📌 Use domain-specific language for each validation point.\n" +
                      "📌 Your response must be unbiased, structured, and based solely on the estimation guidelines."
                    },
                    new
                    {
                        role = "user",
                        content = $"Estimate:\n{JsonConvert.SerializeObject(invLineItem)}\n\nEstimation Guidelines:\n{estimationGuidelines}"
                    }
                },
                functions = new[]
                {
                    new
                    {
                        name = "validate_property_estimate",
                        description = "Validates the estimate line item against guidelines and outputs structured evaluation feedback.",
                        parameters = new
                        {
                            type = "object",
                            properties = new Dictionary<string, object>
                            {
                                ["validation_points"] = new
                                {
                                    type = "array",
                                    description = "Specific validation checks performed against the estimate.",
                                    items = new
                                    {
                                        type = "object",
                                        properties = new Dictionary<string, object>
                                        {
                                            ["point"] = new { type = "string", description = "Name of the validation check (e.g., 'Bid Items')." },
                                            ["status"] = new
                                            {
                                                type = "string",
                                                description = "Validation result status. Must include emoji indicator and text (e.g., '✅ Compliant')."
                                            },
                                            ["notes"] = new { type = "string", description = "Details on how the decision was made." }
                                        },
                                        required = new[] { "point", "status", "notes" }
                                    }
                                },
                                ["summary_conclusion"] = new { type = "string", description = "Overall summary of validation results." },
                                ["recommendation"] = new { type = "string", description = "What action should be taken." },
                                ["final_verdict"] = new { type = "string", @enum = new[] { "Compliant", "Minor Deviations", "Need Manual Review", "Non-Compliant" }, description = "Overall final verdict based on the validation." }
                            },
                            required = new[] { "estimate" }
                        }
                    }
                },
                function_call = new
                {
                    name = "validate_property_estimate"
                },
                temperature = 0.2
            };

            string rawJson = await PostOpenAIAsync("chat/completions", payload);

            Console.WriteLine(rawJson);

            var extractCaseResponse = ParseValidationResponse(rawJson);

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
        public static ExtractedValidationResult ParseValidationResponse(string rawOpenAIResponseJson)
        {
            try
            {
                using var root = JsonDocument.Parse(rawOpenAIResponseJson);

                // Extract: choices[0].message.function_call.arguments
                var functionCallElement = root.RootElement
                    .GetProperty("choices")[0]
                    .GetProperty("message")
                    .GetProperty("function_call");

                string? argumentsJson = functionCallElement
                    .GetProperty("arguments")
                    .GetString();

                if (string.IsNullOrWhiteSpace(argumentsJson))
                {
                    throw new Exception("No function call arguments found in the OpenAI response.");
                }

                var validationResult = JsonSerializer.Deserialize<ExtractedValidationResult>(
                    argumentsJson,
                    new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    });

                if (validationResult == null)
                {
                    throw new Exception("Failed to deserialize ExtractedValidationResult response.");
                }

                return validationResult;
            }
            catch (Exception ex)
            {
                throw new Exception("Error parsing OpenAI Validation response.", ex);
            }
        }
    }
}

using CS.Base.Domain.Claim;
using CS.Base.Domain.OpenAI;
using CS.Infra.OpenAI.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;

namespace CS.Infra.OpenAI.Helpers
{
    public static class OpenAIResponseParser
    {
        public static ClassificationResponse ParseClassificationResponse(string rawOpenAIResponseJson)
        {
            try
            {
                using var root = JsonDocument.Parse(rawOpenAIResponseJson);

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

                var classificationResponse = JsonSerializer.Deserialize<ClassificationResponse>(
                    argumentsJson,
                    new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    });

                if (classificationResponse == null)
                {
                    throw new Exception("Failed to deserialize classification response.");
                }

                return classificationResponse;
            }
            catch (Exception ex)
            {
                throw new Exception("Error parsing OpenAI classification response.", ex);
            }
        }
        public static ExtractedCase ParseExtractCaseResponse(string rawOpenAIResponseJson)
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

                var extractCaseResponse = JsonSerializer.Deserialize<ExtractedCase>(
                    argumentsJson,
                    new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    });

                if (extractCaseResponse == null)
                {
                    throw new Exception("Failed to deserialize LegalCaseEntityExtraction response.");
                }

                return extractCaseResponse;
            }
            catch (Exception ex)
            {
                throw new Exception("Error parsing OpenAI LegalCaseEntityExtraction response.", ex);
            }
        }
        public static ExtractedEstimate ParseExtractEstimateResponse(string rawOpenAIResponseJson)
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

                var extractEstimateResponse = JsonSerializer.Deserialize<ExtractedEstimate>(
                    argumentsJson,
                    new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    });

                if (extractEstimateResponse == null)
                {
                    throw new Exception("Failed to deserialize PropertyEstimateExtraction response.");
                }

                return extractEstimateResponse;
            }
            catch (Exception ex)
            {
                throw new Exception("Error parsing OpenAI PropertyEstimateExtraction response.", ex);
            }
        }
        public static FNOLClaimEntity ParseExtractClaimResponse(string rawOpenAIResponseJson)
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

                var extractClaimResponse = JsonSerializer.Deserialize<FNOLClaimEntity>(
                    argumentsJson,
                    new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    });

                if (extractClaimResponse == null)
                {
                    throw new Exception("Failed to deserialize ParseExtractClaimResponse response.");
                }

                return extractClaimResponse;
            }
            catch (Exception ex)
            {
                throw new Exception("Error parsing OpenAI ParseExtractClaimResponse response.", ex);
            }
        }        
        public static ClaimScore ParseExtractClaimScore(string rawOpenAIResponseJson)
        {
            try
            {
                using var root = JsonDocument.Parse(rawOpenAIResponseJson);

                // Drill down: choices[0].message.function_call.arguments
                var argumentsJson = root.RootElement
                    .GetProperty("choices")[0]
                    .GetProperty("message")
                    .GetProperty("function_call")
                    .GetProperty("arguments")
                    .GetString();

                if (string.IsNullOrWhiteSpace(argumentsJson))
                    throw new InvalidOperationException("No function call arguments found in the OpenAI response.");

                // Handle double-encoded JSON (escaped quotes)
                using var argsDoc = JsonDocument.Parse(argumentsJson);
                string cleanJson = argsDoc.RootElement.GetRawText();

                var options = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                };

                var claimScore = JsonSerializer.Deserialize<ClaimScore>(cleanJson, options);

                if (claimScore is null)
                    throw new InvalidOperationException("Failed to deserialize ClaimScore from function arguments.");

                return claimScore;
            }
            catch (Exception ex)
            {
                throw new ApplicationException("Error parsing OpenAI extractClaimScore response.", ex);
            }
        }
        public static T ParseResponse_OLD<T>(string rawOpenAIResponseJson)
        {
            try
            {
                using var root = JsonDocument.Parse(rawOpenAIResponseJson);

                // Drill into choices[0].message
                var message = root.RootElement
                    .GetProperty("choices")[0]
                    .GetProperty("message");

                string? argumentsJson = null;

                // 1. Function calling case
                /*if (message.TryGetProperty("function_call", out var fnCall) &&
                    fnCall.TryGetProperty("arguments", out var argsElement))
                {
                    argumentsJson = argsElement.GetString();
                }*/

                if (message.TryGetProperty("function_call", out var fnCall) && 
                    fnCall.TryGetProperty("arguments", out var argsElement))
                {
                    argumentsJson = argsElement.ValueKind switch
                    {
                        JsonValueKind.String => argsElement.GetString(),
                        JsonValueKind.Object => argsElement.GetRawText(),
                        _ => throw new InvalidOperationException(
                                $"Unsupported function_call.arguments type: {argsElement.ValueKind}")
                    };
                }

                // 2. Direct JSON output case
                if (string.IsNullOrWhiteSpace(argumentsJson) &&
                    message.TryGetProperty("content", out var contentElement))
                {
                    argumentsJson = contentElement.GetString();
                }

                if (string.IsNullOrWhiteSpace(argumentsJson))
                    throw new InvalidOperationException("No JSON found in OpenAI response (function_call.arguments or content).");

                // Handle double-encoded JSON (escaped quotes case)
                using var argsDoc = JsonDocument.Parse(argumentsJson);
                string cleanJson = argsDoc.RootElement.GetRawText();

                var options = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                };

                var result = JsonSerializer.Deserialize<T>(cleanJson, options);

                if (result is null)
                    throw new InvalidOperationException($"Failed to deserialize {typeof(T).Name} from OpenAI response.");

                return result;
            }
            catch (Exception ex)
            {
                throw new ApplicationException(
                    $"Error parsing OpenAI response into {typeof(T).Name}.", ex);
            }
        }
        public static T ParseResponse<T>(string rawOpenAIResponseJson)
        {
            try
            {
                using var rootDoc = JsonDocument.Parse(rawOpenAIResponseJson);

                var message = rootDoc.RootElement
                    .GetProperty("choices")[0]
                    .GetProperty("message");

                string? argumentsJson = null;

                // 1️⃣ Function calling case
                if (message.TryGetProperty("function_call", out var fnCall) &&
                    fnCall.TryGetProperty("arguments", out var argsElement))
                {
                    argumentsJson = argsElement.ValueKind switch
                    {
                        JsonValueKind.String => argsElement.GetString(),
                        JsonValueKind.Object => argsElement.GetRawText(),
                        _ => throw new InvalidOperationException(
                                $"Unsupported function_call.arguments type: {argsElement.ValueKind}")
                    };
                }

                // 2️⃣ Direct JSON content
                if (string.IsNullOrWhiteSpace(argumentsJson) &&
                    message.TryGetProperty("content", out var contentElement))
                {
                    argumentsJson = contentElement.GetString();
                }

                if (string.IsNullOrWhiteSpace(argumentsJson))
                    throw new InvalidOperationException("No JSON found in OpenAI response.");

                // 3️⃣ Handle double-encoded JSON safely
                JsonNode rootNode;
                try
                {
                    rootNode = JsonNode.Parse(argumentsJson)!;
                }
                catch
                {
                    // Sometimes content is a JSON string containing JSON
                    rootNode = JsonNode.Parse(JsonNode.Parse(argumentsJson)!.GetValue<string>())!;
                }

                // 4️⃣ Normalize ExtractedValue.Value = null → object
                NormalizeExtractedValues(rootNode);

                // 5️⃣ Deserialize
                var options = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                };

                var result = rootNode.Deserialize<T>(options);

                if (result is null)
                    throw new InvalidOperationException(
                        $"Failed to deserialize {typeof(T).Name} from OpenAI response.");

                return result;
            }
            catch (Exception ex)
            {
                throw new ApplicationException(
                    $"Error parsing OpenAI response into {typeof(T).Name}.", ex);
            }
        }
        private static void NormalizeExtractedValues(JsonNode? node)
        {
            if (node is JsonObject obj)
            {
                // Create a snapshot because we may modify the object during iteration
                foreach (var kvp in obj.ToList())
                {
                    var key = kvp.Key;
                    var value = kvp.Value;

                    // 🔴 Core fix: Value = null → structured object
                    if (key == "Value" && value is null)
                    {
                        obj[key] = new JsonObject
                        {
                            ["Value"] = null,
                            ["Notes"] = null
                        };
                    }
                    else
                    {
                        NormalizeExtractedValues(value);
                    }
                }
            }
            else if (node is JsonArray array)
            {
                foreach (var item in array)
                {
                    NormalizeExtractedValues(item);
                }
            }
        }
        public static OpenAIUsage? Parse(string responseJson)
        {
            using var doc = JsonDocument.Parse(responseJson);

            if (!doc.RootElement.TryGetProperty("usage", out var usageEl))
                return null;

            var dto = JsonSerializer.Deserialize<OpenAIUsageDto>(usageEl.GetRawText());
            if (dto == null) return null;

            return new OpenAIUsage
            {
                PromptTokens = dto.PromptTokens,
                CachedPromptTokens = dto.PromptDetails?.CachedTokens ?? 0,
                CompletionTokens = dto.CompletionTokens
            };
        }
        public static OpenAIUsageDto ParseUsage(string rawOpenAIResponseJson)
        {
            try
            {
                using var doc = JsonDocument.Parse(rawOpenAIResponseJson);
                JsonElement root = doc.RootElement;

                // 🔐 Handle double-encoded root JSON
                if (root.ValueKind == JsonValueKind.String)
                {
                    root = JsonDocument
                        .Parse(root.GetString()!)
                        .RootElement;
                }

                if (root.ValueKind != JsonValueKind.Object)
                    throw new InvalidOperationException(
                        $"Expected OpenAI response root to be Object, but was {root.ValueKind}");

                if (!root.TryGetProperty("usage", out var usageElement) ||
                    usageElement.ValueKind != JsonValueKind.Object)
                    throw new InvalidOperationException(
                        "OpenAI response does not contain usage information.");

                return new OpenAIUsageDto
                {
                    PromptTokens = usageElement.TryGetProperty("prompt_tokens", out var prompt)
                        ? prompt.GetInt32()
                        : 0,

                    CompletionTokens = usageElement.TryGetProperty("completion_tokens", out var completion)
                        ? completion.GetInt32()
                        : 0,

                    PromptDetails = usageElement.TryGetProperty("prompt_tokens_details", out var details)
                        && details.ValueKind == JsonValueKind.Object
                        ? new PromptTokenDetailsDto
                        {
                            CachedTokens = details.TryGetProperty("cached_tokens", out var cached)
                                ? cached.GetInt32()
                                : 0
                        }
                        : null
                };
            }
            catch (Exception ex)
            {
                throw new ApplicationException(
                    "Failed to parse OpenAI usage details.", ex);
            }
        }
    }
}

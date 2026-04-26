using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace CS.Base.Helpers.OpenAI
{
    public static class OpenAiFunctionParser
    {
        public static T ParseFunctionArguments<T>(string rawOpenAIResponseJson)
        {
            try
            {
                using var root = JsonDocument.Parse(rawOpenAIResponseJson);

                // Navigate to choices[0].message.function_call.arguments
                var argumentsJson = root.RootElement
                    .GetProperty("choices")[0]
                    .GetProperty("message")
                    .GetProperty("function_call")
                    .GetProperty("arguments")
                    .GetString();

                if (string.IsNullOrWhiteSpace(argumentsJson))
                    throw new InvalidOperationException("No function call arguments found in the OpenAI response.");

                // Handle double-encoded JSON (sometimes arguments is a JSON string)
                string cleanJson;
                try
                {
                    using var argsDoc = JsonDocument.Parse(argumentsJson);
                    cleanJson = argsDoc.RootElement.GetRawText();
                }
                catch (JsonException)
                {
                    cleanJson = argumentsJson; // already clean
                }

                var options = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true,
                    ReadCommentHandling = JsonCommentHandling.Skip,
                    AllowTrailingCommas = true
                };

                var result = JsonSerializer.Deserialize<T>(cleanJson, options);

                if (result == null)
                    throw new InvalidOperationException($"Failed to deserialize {typeof(T).Name} from function arguments.");

                return result;
            }
            catch (Exception ex)
            {
                throw new ApplicationException($"Error parsing OpenAI function-call response into {typeof(T).Name}.", ex);
            }
        }
    }
}

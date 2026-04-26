using System.Text.Json;

namespace ClaimsCoPilot.Helpers
{
    public static class MetricSchemaLoader
    {
        public static string SchemaJson(string filePath)
        {
            var json = File.ReadAllText(filePath);
            return json;
        }
        public static Dictionary<string, object> LoadSchemas(string filePath)
        {
            var json = File.ReadAllText(filePath);
            var metrics = JsonSerializer.Deserialize<Dictionary<string, MetricDefinition>>(json,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;

            var schemaDict = new Dictionary<string, object>();

            foreach (var kvp in metrics)
            {
                schemaDict[kvp.Key] = BuildMetricSchema(kvp.Value);
            }

            return schemaDict;
        }

        private static object BuildMetricSchema(MetricDefinition def)
        {
            object valueSchema = def.ValueType.ToLower() switch
            {
                "boolean" => new { type = "boolean", description = def.ValueDescription },
                "number" => new { type = "number", description = def.ValueDescription },
                _ => new { type = "string", description = def.ValueDescription }
            };

            var props = new Dictionary<string, object>
            {
                ["Value"] = valueSchema,
                ["Notes"] = new { type = "string", description = def.Notes },
                ["Reasoning"] = new { type = "string", description = def.Reasoning },

                // auto-add references as an array of doc/page IDs
                ["References"] = new
                {
                    type = "array",
                    description = "List of documents/pages used from vector store context.  Use the format: '<DocName>, Page <Number>",
                    items = new { type = "string" } // e.g., "Doc123_Page5"
                },
                ["ConfidenceLabel"] = new
                {
                    type = "string",
                    description = "Confidence bucket (Low, Medium, High)"
                },
                ["ConfidenceValue"] = new
                {
                    type = "number",
                    description = "Confidence score as float between 0 and 1"
                }
            };

            return new
            {
                type = "object",
                description = def.Desc,
                properties = props
            };
        }
    }
    public class MetricDefinition
    {
        public string Desc { get; set; }
        public string ValueType { get; set; } = "string"; // string/boolean/number
        public string ValueDescription { get; set; }
        public string Notes { get; set; }
        public string Reasoning { get; set; }
        public bool IsBoolean { get; set; } = false;
    }
}

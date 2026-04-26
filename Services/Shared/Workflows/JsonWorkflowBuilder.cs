using CS.Base.Domain;
using CS.Base.Entities.Workflow;
//using k8s.Models;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;

namespace CS.Services.Shared.Workflows
{
    public class JsonWorkflowBuilder : IWorkflowBuilder
    {
        private readonly IWebHostEnvironment _env;

        public JsonWorkflowBuilder(IWebHostEnvironment env)
        {
            _env = env;
        }

        public WorkflowDefinition Build(object context, AuthenticatedUserInfo? authenticatedUserInfo)
        {
            var contextDict = FlattenObjectToDictionary(context);
            
            // Determine the workflow file to load
            if (!contextDict.TryGetValue("Name", out var nameValue))
                throw new InvalidOperationException("Context must contain 'Name'");

            string fileName = $"{nameValue.ToString()?.ToLowerInvariant()}.json";
            string filePath = Path.Combine(_env.ContentRootPath, "Workflows", "Claim", fileName);

            if (!File.Exists(filePath))
                throw new FileNotFoundException($"Workflow file not found: {fileName}");

            string json = File.ReadAllText(filePath);
            var definition = JsonSerializer.Deserialize<WorkflowDefinition>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            }) ?? throw new InvalidOperationException("Failed to deserialize workflow");

            definition.SaaSTenantId = contextDict["SaaSTenantId"];
            definition.TrigerredBy = contextDict["TrigerredBy"];
            definition.TargetEntityType = contextDict["TargetEntityType"];
            definition.TargetEntityId = contextDict["TargetEntityId"];
            definition.ReferenceId = contextDict["ReferenceId"];

            // Replace placeholders in steps
            foreach (var step in definition.Steps)
            {
                //if (step.Inputs is null) continue;

                foreach (var key in step.Inputs.Keys.ToList())
                {
                    step.Inputs[key] = ReplaceTokens(step.Inputs[key], contextDict);
                }
            }

            return definition;
        }

        private static string ReplaceTokens(string input, Dictionary<string, string> tokens)
        {
            foreach (var kvp in tokens)
            {
                input = input.Replace($"{{{kvp.Key}}}", kvp.Value);
            }
            return input;
        }

        private static Dictionary<string, string> FlattenObjectToDictionary(object obj)
        {
            var dict = new Dictionary<string, string>();
            if (obj == null) return dict;

            foreach (var prop in obj.GetType().GetProperties())
            {
                var val = prop.GetValue(obj)?.ToString();
                if (val != null)
                    dict[prop.Name] = val;
            }

            return dict;
        }
    }
}

using CS.Base.Domain.Claim;
using CS.Base.Helpers.OpenAI;
using CS.Base.Interfaces.Llm;
using CS.Base.Interfaces.OpenAI;
using CS.Base.Settings;
using CS.Infra.OpenAI.Helpers;
using CS.Infra.OpenAI.Interfaces;
using CS.Infra.OpenAI.Models;
using CS.Infrastructure.Http.Interfaces;
using Microsoft.Extensions.Options;
using Microsoft.Graph.Models;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Infra.OpenAI.Clients
{
    public class OpenAIClaimsClient : OpenAIClientBase, IOpenAIClaimsClient
    {
        public OpenAIClaimsClient(ICSHttpClient csHttpClient, IOptions<OpenAISettings> options, IAIExecutionContextAccessor aiContext, IOpenAIUsageTracker OAIUsageTracker)
            : base(csHttpClient, options, aiContext, OAIUsageTracker) { }
        
        public async Task<NextActionDeltaDto> GetNextBestActionsAsync(string context, string existingTasks)
        {
            var payload = new
            {
                model = "gpt-4o",
                messages = new[]
                {
                    new
                    {
                        role = "system",
                        content =
                            "You are an insurance claims assistant. " +
                            "A new document has been ingested for a claim. " +
                            "You must analyze the new document in the context of the existing task list " +
                            "and return ALL of the CHANGES required: new tasks, updates to existing tasks, or tasks to remove. " +
                            "Do not repeat the full task list. " +
                            "Always return every applicable change, not just one. " +
                            "If a task is no longer relevant because it has been invalidated, completed by evidence, or contradicted by new information, " +
                            "return it with Action = 'Remove' and explain why in Notes. " +
                            "If a task is still relevant but needs refinement, return it with Action = 'Update'. " +
                            "If a brand new task is needed, return it with Action = 'Add'. " +
                            "Every task must be concrete, professional, and directly tied to claim handling."
                    },

                    // ------------------- REAL INPUT -------------------
                    new { role = "user", content = existingTasks },
                    new { role = "user", content = context }
                },
                functions = new[]
                {
                    new
                    {
                        name = "update_next_action_tasks",
                        description =
                            "Return all delta changes (Add, Update, Remove) to the claim tasks " +
                            "after reviewing the new document in context of the existing tasks.",
                        parameters = new
                        {
                            type = "object",
                            properties = new Dictionary<string, object>
                            {
                                ["Changes"] = new
                                {
                                    type = "array",
                                    description = "List of ALL task changes (can include multiple Add, Update, Remove actions at once).",
                                    items = new
                                    {
                                        type = "object",
                                        properties = new Dictionary<string, object>
                                        {
                                            ["Action"] = new { type = "string", description = "Type of change: Add | Update | Remove" },
                                            ["TaskId"] = new { type = "string", description = "Reference to existing task ID (for Update/Remove), or new unique ID (for Add)." },
                                            ["Title"] = new { type = "string", description = "Short task title (for Add/Update)." },
                                            ["Description"] = new { type = "string", description = "Concise task description (for Add/Update)." },
                                            ["Notes"] = new { type = "string", description = "Why this task is needed or why it was updated/removed." },
                                            ["AssignedTo"] = new { type = "string", description = "Random realistic human name (only for Add)." },
                                            ["Role"] = new { type = "string", description = "Professional role for Add/Update." },
                                            ["ConfidenceScore"] = new { type = "number", description = "Confidence/priority score between 0 and 1 (for Add/Update)." }
                                        },
                                        required = new[] { "Action", "TaskId" }
                                    }
                                }
                            },
                            required = new[] { "Changes" }
                        }
                    }
                },
                function_call = new { name = "update_next_action_tasks" },
                temperature = 0.3
            };

            string rawJson = await PostOpenAIAsync("chat/completions", payload);

            Console.WriteLine($"claim extracted by llm: \n {rawJson}");

            var nextActions = OpenAIResponseParser.ParseResponse<NextActionDeltaDto>(rawJson);

            return nextActions;
        }

        public async Task<EmailTemplatesDto> GetCannedEmailTemplatesAsync(string context)
        {
            var payload = new
            {
                model = "gpt-4o",
                messages = new[]
                {
                    new
                    {
                        role = "system",
                        content =
                            "You are an insurance claims assistant. " +
                            "Given the full claimText, you must generate up to 3 canned email templates " +
                            "that a claims adjuster can send to relevant parties (e.g., claimant, insured, witness). " +
                            "The emails should be professional, concise, and tied directly to the details in the claim. " +
                            "Each email must be suitable for embedding in an HTML UI (use <div>, <p>, <strong>, <ul> etc.). " +
                            "Do not return explanations, only the JSON with the email templates. " +
                            "Limit to a maximum of 3 templates per claim."
                    },

                    // ------------------- REAL INPUT -------------------
                    new { role = "user", content = context }
                },
                functions = new[]
                {
                    new
                    {
                        name = "generate_email_templates",
                        description =
                            "Generate up to 3 pre-canned email templates based on the claimText. " +
                            "Templates should be HTML-formatted for embedding in UI.",
                        parameters = new
                        {
                            type = "object",
                            properties = new Dictionary<string, object>
                            {
                                ["Templates"] = new
                                {
                                    type = "array",
                                    description = "List of up to 3 email templates in HTML.",
                                    items = new
                                    {
                                        type = "object",
                                        properties = new Dictionary<string, object>
                                        {
                                            ["TemplateId"] = new { type = "string", description = "Unique identifier for the template." },
                                            ["Subject"] = new { type = "string", description = "Email subject line." },
                                            ["BodyHtml"] = new { type = "string", description = "HTML-formatted email body ready for UI embedding." },
                                            ["RecipientType"] = new { type = "string", description = "Intended recipient: Claimant | Insured | Witness | Other." }
                                        },
                                        required = new[] { "TemplateId", "Subject", "BodyHtml" }
                                    }
                                }
                            },
                            required = new[] { "Templates" }
                        }
                    }
                },
                function_call = new { name = "generate_email_templates" },
                temperature = 0.4
            };

            string rawJson = await PostOpenAIAsync("chat/completions", payload);

            Console.WriteLine($"Generated email templates: \n {rawJson}");

            var emailTemplates = OpenAIResponseParser.ParseResponse<EmailTemplatesDto>(rawJson);

            return emailTemplates;
        }
    }
}

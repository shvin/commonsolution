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
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Infra.OpenAI.Clients
{
    public class OpenAIExtractCaseClient : OpenAIClientBase, IOpenAIExtractCaseClient
    {
        public OpenAIExtractCaseClient(ICSHttpClient csHttpClient, IOptions<OpenAISettings> options, IAIExecutionContextAccessor aiContext, IOpenAIUsageTracker OAIUsageTracker)
            : base(csHttpClient, options, aiContext, OAIUsageTracker) { }

        public async Task<ExtractedCase> ExtractCaseFromDocumentTextAsync(string documentText)
        {
            //string promptWithDocument = DocumentClassificationPrompt.Prompt.Replace("[DOCUMENT_TEXT]", documentText);

            var payload = new
            {
                model = "gpt-4o", // ensure model supports function calling
                messages = new[]
                {
                    new { role = "system", content = "You are a legal assistant that reads legal texts and extracts case information in a structured format. For each field, provide both the extracted value and detailed notes explaining how and where the information was found in the text." },
                    new { role = "user", content = documentText }
                },
                functions = new[]
                {
                    new
                    {
                        name = "populate_legal_case_entity",
                        description = "Populate the LegalCaseEntity object from the provided legal text, including notes explaining the context or reasoning used to extract each field.",
                        parameters = new
                        {
                            type = "object",
                            properties = new Dictionary<string, object>
                            {
                                ["CaseTitle"] = CreateProperty(
                                    "Concatenate the name(s) of the plaintiff(s) and defendant(s) in the format: 'Plaintiff(s) vs. Defendant(s)'."
                                ),
                                ["CaseNumber"] = CreateProperty(
                                    "The official case number or suit number (e.g., 'CS/788/2018')."
                                ),
                                ["CaseType"] = CreateProperty(
                                    "Type of case, such as 'Civil' or 'Criminal'."
                                ),
                                ["CourtName"] = CreateProperty(
                                    "The full name of the court where the case was heard."
                                ),
                                ["JudgeName"] = CreateProperty(
                                    "The name of the judge presiding over the case."
                                ),
                                ["Status"] = CreateProperty(
                                    "The current status of the case (e.g., 'Open', 'Closed')."
                                ),
                                ["FilingDate"] = CreateDateProperty(
                                    "The filing date of the case in 'yyyy-mm-dd' format."
                                ),
                                ["JudgmentDate"] = CreateDateProperty(
                                    "The judgment date of the case in 'yyyy-mm-dd' format."
                                ),
                                ["DecretalAmount"] = CreateNumberProperty(
                                    "The awarded decretal amount in Indian Rupees (e.g., 1300000)."
                                ),
                                ["InterestRate"] = CreateNumberProperty(
                                    "The interest rate percentage awarded by the court (e.g., 9)."
                                ),
                                ["CostsAwarded"] = CreateNumberProperty(
                                    "The amount of costs awarded by the court in Indian Rupees."
                                )
                            },
                            required = new[]
                            {
                                "CaseTitle", "CaseNumber", "CaseType", "CourtName", "JudgeName",
                                "Status", "FilingDate", "JudgmentDate", "DecretalAmount",
                                "InterestRate", "CostsAwarded"
                            }
                        }
                    }
                },
                function_call = new
                {
                    name = "populate_legal_case_entity"
                },
                temperature = 0.2
            };

            string rawJson = await PostOpenAIAsync("chat/completions", payload);

            var extractCaseResponse = OpenAIResponseParser.ParseExtractCaseResponse(rawJson);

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

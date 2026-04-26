using CS.Base.Domain.Case;
using CS.Base.Domain.Claim;
using CS.Base.Enums;
using CS.Base.Interfaces.Llm;
using CS.Base.Interfaces.OpenAI;
using CS.Base.Settings;
using CS.Infra.OpenAI.Helpers;
using CS.Infra.OpenAI.Interfaces;
using CS.Infra.OpenAI.Models;
using CS.Infrastructure.Http.Interfaces;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Infra.OpenAI.Clients
{
    public class OpenAILegalCaseClient : OpenAIClientBase, IOpenAILegalCaseClient
    {
        public OpenAILegalCaseClient(ICSHttpClient csHttpClient, IOptions<OpenAISettings> options, IAIExecutionContextAccessor aiContext, IOpenAIUsageTracker OAIUsageTracker)
            : base(csHttpClient, options, aiContext, OAIUsageTracker) { }
        public async Task<AIExtractedCase> ExtractCaseAsync(string caseCreationContent)
        {
            var payload = new
            {
                model = "gpt-5.1",
                temperature = 0.1,
                messages = new[]
                {
                    new
                    {
                        role = "system",
                        content =
                            "You are a senior legal data extraction engine.\n\n" +

                            "Your task:\n" +
                            "Extract GENERIC case metadata suitable for INITIAL CASE SETUP in a legal case management system.\n\n" +

                            "STRICT NON-NEGOTIABLE RULES:\n" +
                            "1. NEVER guess or invent data.\n" +
                            "2. Every scalar field MUST be returned as:\n" +
                            "{\n" +
                            "  \"value\": <string|boolean|null>,\n" +
                            "  \"confidence\": <number between 0.0 and 1.0>,\n" +
                            "  \"sourceSnippet\": {\n" +
                            "    \"text\": <verbatim document text>,\n" +
                            "    \"page\": <1-based page number>\n" +
                            "  } | null\n" +
                            "}\n" +
                            "3. sourceSnippet rules:\n" +
                            "   - text MUST be copied verbatim from the document\n" +
                            "   - max length: 300 characters\n" +
                            "   - page MUST be the page where the text appears\n" +
                            "   - if inferred (not explicitly written), sourceSnippet MUST be null\n" +
                            "4. Confidence rules:\n" +
                            "   - 1.0 → explicitly stated verbatim\n" +
                            "   - ≤ 0.8 → inferred from legal structure\n" +
                            "   - 0.0 → missing\n" +
                            "5. DO NOT extract facts, allegations, evidence, monetary claims, properties, or contract terms.\n" +
                            "6. Normalize parties strictly:\n" +
                            "   - Legal entities → parties[]\n" +
                            "   - Humans (partners, SPA holders, signatories) → partyPersons[]\n" +
                            "7. causeTitle MUST be:\n" +
                            "   \"<Primary Party A> vs <Primary Party B>\"\n" +
                            "   If not safely derivable, set value = null and add a warning.\n" +
                            "8. Populate warnings[] when:\n" +
                            "   - Case number missing\n" +
                            "   - Parties ambiguous\n" +
                            "   - Court or jurisdiction inferred\n" +
                            "9. Dates must be ISO-8601 (yyyy-MM-dd) only if explicitly present.\n" +
                            "10. Return ONLY a function call. No prose. No explanations.\n\n" +

                            "ADDITIONAL GUARDRAILS (MANDATORY):\n\n" +

                            "1. You must assess whether the document contains sufficient information\n" +
                            "   to create a legal case record.\n\n" +

                            "2. Populate extractionMeta as follows:\n" +
                            "   - extractionStatus:\n" +
                            "       * Complete → all core identifiers present\n" +
                            "       * Partial → some identifiers present\n" +
                            "       * Insufficient → no reliable case identity possible\n" +
                            "   - confidenceScore:\n" +
                            "       Average confidence of caseIdentity and court fields\n" +
                            "   - blockingIssues:\n" +
                            "       List reasons such as:\n" +
                            "       * \"No case number found\"\n" +
                            "       * \"No court identified\"\n" +
                            "       * \"Parties not identifiable\"\n" +
                            "   - recommendedAction:\n" +
                            "       * \"Proceed with case creation\"\n" +
                            "       * \"Require human review\"\n" +
                            "       * \"Request additional document from user\"\n\n" +

                            "3. If extractionStatus is Insufficient:\n" +
                            "   - DO NOT infer missing data\n" +
                            "   - DO NOT fabricate placeholders\n" +
                            "   - Still return the full schema with null values\n"
                    },

                    // ------------------- REAL INPUT -------------------
                    new
                    {
                        role = "user",
                        content = caseCreationContent
                    }
                },

                functions = new[]
                {
                    new
                    {
                        name = "populate_legal_case_entity",
                        description = "Extracts normalized legal case metadata for case setup. All fields must follow strict extraction rules and defaults.",
                        parameters = new
                        {
                            type = "object",
                            properties = new Dictionary<string, object>
                            {
                                ["caseIdentity"] = new
                                {
                                    type = "object",
                                    properties = new Dictionary<string, object>
                                    {
                                        ["caseNumber"] = ValueWithConfidenceAndPage("Official case or reference number."),
                                        ["caseYear"] = ValueWithConfidenceAndPage("Year of institution."),
                                        ["caseTitle"] = ValueWithConfidenceAndPage("Short internal label like 'Civil Suit', 'Execution Petition', 'Arbitration'."),
                                        ["causeTitle"] = ValueWithConfidenceAndPage("Derived cause title: 'Party A vs Party B'."),
                                        ["linkedCases"] = new
                                        {
                                            type = "array",
                                            items = new { type = "string" }
                                        }
                                    }
                                },
                                ["court"] = new
                                {
                                    type = "object",
                                    properties = new Dictionary<string, object>
                                    {
                                        ["name"] = ValueWithConfidenceAndPage("Name of court or tribunal."),
                                        ["location"] = ValueWithConfidenceAndPage("City or place."),
                                        ["level"] = ValueWithConfidenceAndPage("District Court | High Court | Supreme Court | Arbitral Tribunal."),
                                        ["jurisdictionType"] = ValueWithConfidenceAndPage("Original | Appellate | Execution | Arbitration.")
                                    }
                                },
                                ["classification"] = new
                                {
                                    type = "object",
                                    properties = new Dictionary<string, object>
                                    {
                                        ["category"] = ValueWithConfidenceAndPage("Civil | Criminal."),
                                        ["subType"] = ValueWithConfidenceAndPage("Suit | Execution Petition | Arbitration | Appeal."),
                                        ["stage"] = ValueWithConfidenceAndPage("Trial | Execution | Adjudication | Appeal.")
                                    }
                                },
                                ["parties"] = new
                                {
                                    type = "array",
                                    items = new
                                    {
                                        type = "object",
                                        properties = new Dictionary<string, object>
                                        {
                                            ["partyId"] = ValueWithConfidenceAndPage("Stable identifier like P1, D1, C1."),
                                            ["role"] = ValueWithConfidenceAndPage("Plaintiff | Defendant | Claimant | Respondent | Decree Holder | Judgment Debtor."),
                                            ["name"] = ValueWithConfidenceAndPage("Legal name of party."),
                                            ["type"] = ValueWithConfidenceAndPage("Individual | Company | LLP | Government."),
                                            ["representation"] = ValueWithConfidenceAndPage("Through counsel / SPA / partners.")
                                        }
                                    }
                                },
                                ["partyPersons"] = new
                                {
                                    type = "array",
                                    items = new
                                    {
                                        type = "object",
                                        properties = new Dictionary<string, object>
                                        {
                                            ["name"] = ValueWithConfidenceAndPage("Person name."),
                                            ["associatedPartyId"] = ValueWithConfidenceAndPage("Links to partyId."),
                                            ["capacity"] = ValueWithConfidenceAndPage("Partner | SPA Holder | Authorized Signatory.")
                                        }
                                    }
                                },
                                ["outcome"] = new
                                {
                                    type = "object",
                                    properties = new Dictionary<string, object>
                                    {
                                        ["status"] = ValueWithConfidenceAndPage("Pending / Disposed"),
                                        ["reliefGranted"] = ValueWithConfidenceAndPage("Whether relief granted"),
                                        ["costsAwarded"] = ValueWithConfidenceAndPage("Whether costs awarded")
                                    }
                                },
                                ["warnings"] = new
                                {
                                    type = "array",
                                    items = new { type = "string" }
                                },
                                ["extractionMeta"] = new
                                {
                                    type = "object",
                                    properties = new Dictionary<string, object>
                                    {
                                        ["extractionStatus"] = CreateProperty(
                                            "Complete | Partial | Insufficient"
                                        ),
                                        ["confidenceScore"] = new
                                        {
                                            type = "number",
                                            minimum = 0,
                                            maximum = 1
                                        },
                                        ["blockingIssues"] = new
                                        {
                                            type = "array",
                                            items = new { type = "string" }
                                        },
                                        ["recommendedAction"] = CreateProperty(
                                            "Proceed with case creation | Require human review | Request additional document"
                                        )
                                    }
                                },
                            },
                            required = new[]
                            {
                                "caseIdentity",
                                "court",
                                "classification",
                                "parties",
                                "partyPersons",
                                "outcome",
                                "warnings",
                                "extractionMeta"
                            }
                        }
                    }
                },

                function_call = new { name = "populate_legal_case_entity" }
            };

            //Console.WriteLine($"Using payload: \n {JsonConvert.SerializeObject(payload)}");

            string rawJson = await PostOpenAIAsync("chat/completions", payload);

            //Console.WriteLine($"Completed Case Extraction: \n {rawJson}");

            var aiExtractedCase = OpenAIResponseParser.ParseResponse<AIExtractedCase>(rawJson);

            aiExtractedCase = EnforceExtractionGuardrails(aiExtractedCase);

            return aiExtractedCase;
        }
        public async Task<DiaryEntryAISummaryDTO> SummarizeDiaryEntryAsync(string diaryEntryContent)
        {
            var payload = new
            {
                model = "gpt-5.1",
                messages = new[]
                {
                    new
                    {
                        role = "system",
                        content =
                            "You are an expert legal case management assistant. " +
                            "Your task is to analyze raw text from a lawyer's case notes and structured metadata. " +

                            "PART 1: NOTE METADATA\n" +
                            "1. Title: Create a short, professional headline (3–6 words).\n" +
                            "2. Summary: Write exactly ONE concise sentence (max 25 words).\n" +
                            "3. Category: Classify the note.\n" +
                            "4. Urgency: Detect if immediate attention is required.\n\n" +

                            "PART 2: PROCEDURAL AI INSIGHTS\n" +
                            "Analyze the same case note and provide concise procedural insights suitable for a lawyer dashboard.\n" +
                            "Do NOT speculate facts not present.\n" +
                            "Do NOT give legal advice.\n" +
                            "Use neutral, court-safe language.\n\n" +

                            "Return ONLY valid JSON via the function call. No explanations."
                    },

                    // ------------------- REAL INPUT -------------------
                    new
                    {
                        role = "user",
                        content = diaryEntryContent
                    }
                },

                functions = new[]
                {
                    new
                    {
                        name = "summarize_diary_entry",
                        description = "Extracts structured note metadata and procedural AI insights from raw legal notes text.",
                        parameters = new
                        {
                            type = "object",
                            properties = new Dictionary<string, object>
                            {
                                // ---------------- PART 1: EXISTING ----------------
                                ["EntryTitle"] = new
                                {
                                    type = "string",
                                    description = "A concise, professional headline (max 6 words)."
                                },
                                ["OneLineSummary"] = new
                                {
                                    type = "string",
                                    description = "A single factual sentence summarizing the core event (max 25 words)."
                                },
                                ["Category"] = new
                                {
                                    type = "string",
                                    description = "Allowed values: 'Court Hearing', 'Client Communication', 'Document Filing', 'Financial', 'Internal Note', 'Other'."
                                },
                                ["NextActionDate"] = new
                                {
                                    type = "string",
                                    description = "If a specific future date is mentioned, extract it in YYYY-MM-DD format. Otherwise null."
                                },
                                ["IsUrgent"] = new
                                {
                                    type = "boolean",
                                    description = "True if the text implies urgency or immediate attention."
                                },

                                // ---------------- PART 2: NEW ----------------
                                ["AIInsights"] = new
                                {
                                    type = "object",
                                    properties = new Dictionary<string, object>
                                    {
                                        ["ProceduralStage"] = new
                                        {
                                            type = "string",
                                            description = "Procedural stage such as Filing, Hearing, Execution, Compliance, Payment, Internal Review, or Not specified."
                                        },
                                        ["KeyLegalImplication"] = new
                                        {
                                            type = "string",
                                            description = "One short sentence explaining why this entry matters procedurally."
                                        },
                                        ["RiskLevel"] = new
                                        {
                                            type = "string",
                                            description = "One of: Low, Medium, High."
                                        },
                                        ["RecommendedActions"] = new
                                        {
                                            type = "array",
                                            items = new { type = "string" },
                                            description = "1–3 concise, procedural next steps."
                                        },
                                        ["DeadlineOrNextDate"] = new
                                        {
                                            type = "string",
                                            description = "Relative deadline if mentioned (e.g. 'Within four weeks'), otherwise 'Not specified'."
                                        },
                                        ["ConfidenceLevel"] = new
                                        {
                                            type = "string",
                                            description = "High, Medium, or Low based on clarity of information."
                                        }
                                    },
                                    required = new[]
                                    {
                                        "ProceduralStage",
                                        "KeyLegalImplication",
                                        "RiskLevel",
                                        "RecommendedActions",
                                        "DeadlineOrNextDate",
                                        "ConfidenceLevel"
                                    }
                                }
                            },
                            required = new[]
                            {
                                "EntryTitle",
                                "OneLineSummary",
                                "Category",
                                "IsUrgent",
                                "AIInsights"
                            }
                        }
                    }
                },

                function_call = new { name = "summarize_diary_entry" },
                temperature = 0.3
            };

            string rawJson = await PostOpenAIAsync("chat/completions", payload);

            Console.WriteLine($"Completed Diary Summarization: \n {rawJson}");

            var diaryEntryAISummaryDTO = OpenAIResponseParser.ParseResponse<DiaryEntryAISummaryDTO>(rawJson);

            return diaryEntryAISummaryDTO;
        }
        public async Task<LegalClauseRedraftDTO> RedraftClauseAsync(string clauseText)
        {
            var payload = new
            {
                model = "gpt-5.1",
                messages = new[]
                {
            new
            {
                role = "system",
                content =
                    "You are an expert legal drafting assistant specializing in contract redrafting and clause refinement. " +

                    "Your task is to review and give a much cleaner professionally drafted version of this entire clause while keeping the same legal meaning. " +

                    "Important instructions:\n" +
                    "1. Do NOT change the structure of the clause.\n" +
                    "2. Do NOT introduce numbering, bullet points, or sub-clauses.\n" +
                    "3. Keep the output as a single paragraph unless the original text already contains multiple paragraphs.\n" +
                    "4. Do NOT add new legal concepts or interpretations.\n" +
                    "5. Only improve grammar, clarity, and professional legal drafting style.\n" +

                    "OUTPUT REQUIREMENTS:\n" +
                    "Return the improved clause and a brief explanation of drafting improvements.\n" +
                    "Return ONLY valid JSON using the function call. Do not include explanations outside JSON."
            },

            new
            {
                role = "user",
                content = clauseText
            }
        },

                functions = new[]
                {
            new
            {
                name = "redraft_legal_clause",
                description = "Reviews a legal clause and produces a cleaner professionally drafted version while preserving the same legal meaning.",
                parameters = new
                {
                    type = "object",
                    properties = new Dictionary<string, object>
                    {
                        ["RedraftedClause"] = new
                        {
                            type = "string",
                            description = "A professionally drafted improved version of the clause while preserving the original legal meaning."
                        },
                        ["DraftingNotes"] = new
                        {
                            type = "array",
                            items = new { type = "string" },
                            description = "1–3 short notes explaining improvements made (clarity, grammar, structure, etc)."
                        },
                        ["MeaningChanged"] = new
                        {
                            type = "boolean",
                            description = "Should always be false unless the model detects unavoidable meaning change."
                        },
                        ["ConfidenceLevel"] = new
                        {
                            type = "string",
                            description = "High, Medium, or Low based on how confidently the clause meaning was preserved."
                        }
                    },
                    required = new[]
                    {
                        "RedraftedClause",
                        "DraftingNotes",
                        "MeaningChanged",
                        "ConfidenceLevel"
                    }
                }
            }
        },

                function_call = new { name = "redraft_legal_clause" },
                temperature = 0.2
            };

            string rawJson = await PostOpenAIAsync("chat/completions", payload);

            Console.WriteLine($"Completed Clause Redrafting:\n {rawJson}");

            var result = OpenAIResponseParser.ParseResponse<LegalClauseRedraftDTO>(rawJson);

            return result;
        }
        public async Task<ClauseEditResultDTO> EditClauseAsync(string clauseText, ClauseEditType editType)
        {
            var payload = new
            {
                model = "gpt-5.1",
                messages = new[]
                {
                    new
                    {
                        role = "system",
                        content = BuildSystemPrompt(editType)
                    },
                    new
                    {
                        role = "user",
                        content = clauseText
                    }
                },

                functions = new[]
                {
                    new
                    {
                        name = "edit_legal_clause",
                        description = "Edits a legal clause based on the requested edit type.",
                        parameters = new
                        {
                            type = "object",
                            properties = new Dictionary<string, object>
                            {
                                ["EditedClause"] = new
                                {
                                    type = "string"
                                },
                                ["EditType"] = new
                                {
                                    type = "string"
                                },
                                ["ChangesSummary"] = new
                                {
                                    type = "array",
                                    items = new { type = "string" }
                                },
                                ["MeaningChanged"] = new
                                {
                                    type = "boolean"
                                },
                                ["RiskLevel"] = new
                                {
                                    type = "string"
                                },
                                ["ConfidenceLevel"] = new
                                {
                                    type = "string"
                                }
                            },
                            required = new[]
                            {
                                "EditedClause",
                                "EditType",
                                "ChangesSummary",
                                "MeaningChanged",
                                "RiskLevel",
                                "ConfidenceLevel"
                            }
                        }
                    }
                },

                function_call = new { name = "edit_legal_clause" },
                temperature = GetTemperature(editType)
            };

            string rawJson = await PostOpenAIAsync("chat/completions", payload);

            Console.WriteLine($"Completed Clause Redrafting:\n {rawJson}");

            return OpenAIResponseParser.ParseResponse<ClauseEditResultDTO>(rawJson);
        }

        /* Helpers */
        object ValueWithConfidenceAndPage(string description) => new
        {
            type = "object",
            properties = new
            {
                value = CreateProperty(description),
                confidence = new { type = "number", minimum = 0, maximum = 1 },
                sourceSnippet = new
                {
                    type = "object",
                    properties = new
                    {
                        text = new
                        {
                            type = "string",
                            maxLength = 300,
                            description = "Verbatim supporting text"
                        },
                        page = new
                        {
                            type = "integer",
                            minimum = 1,
                            description = "1-based page number"
                        }
                    }
                }
            },
            required = new[] { "value", "confidence", "sourceSnippet" }
        };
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
        public static AIExtractedCase EnforceExtractionGuardrails(AIExtractedCase c)
        {
            var hasCaseNumber =
                c.CaseIdentity.CaseNumber?.Confidence >= 0.8;

            var hasCauseTitle =
                c.CaseIdentity.CauseTitle?.Confidence >= 0.8;

            var hasCourtAndParties =
                c.Court.Name?.Confidence >= 0.8 &&
                c.Parties.Count >= 2;

            if (hasCaseNumber || hasCauseTitle || hasCourtAndParties)
            {
                var status =
                    c.ExtractionMeta.ConfidenceScore >= 0.8
                        ? "Complete"
                        : "Partial";

                c.ExtractionMeta.ExtractionStatus = new ExtractedValue
                {
                    Value = status,
                    Notes = status == "Complete"
                        ? "Core case identifiers are sufficiently present."
                        : "Some core identifiers are present, but confidence is below threshold."
                };

                c.ExtractionMeta.RecommendedAction = new ExtractedValue
                {
                    Value = status == "Complete"
                        ? "Proceed with case creation"
                        : "Require human review",
                    Notes = status == "Complete"
                        ? "Automated case creation is safe based on extracted confidence."
                        : "Human validation recommended due to partial or low-confidence extraction."
                };
            }
            else
            {
                c.ExtractionMeta.ExtractionStatus = new ExtractedValue
                {
                    Value = "Insufficient",
                    Notes = "No reliable case identity could be established from the provided document."
                };

                c.ExtractionMeta.RecommendedAction = new ExtractedValue
                {
                    Value = "Request additional document from user",
                    Notes = "A clearer or more complete document is required to proceed."
                };
            }

            return c;
        }
        private double GetTemperature(ClauseEditType type)
        {
            return type switch
            {
                ClauseEditType.Rewrite => 0.1,
                ClauseEditType.Redraft => 0.2,
                ClauseEditType.Simplify => 0.2,
                ClauseEditType.Format => 0.1,
                ClauseEditType.Strengthen => 0.3,
                ClauseEditType.Weaken => 0.3,
                ClauseEditType.MakeMutual => 0.3,
                _ => 0.4
            };
        }
        private string BuildSystemPrompt(ClauseEditType editType)
        {
            var baseRules =
                "You are an expert legal drafting assistant.\n\n" +

                "GENERAL RULES:\n" +
                "- Preserve legal meaning unless explicitly instructed otherwise.\n" +
                "- Use precise legal language.\n" +
                "- Do not introduce ambiguity.\n\n";

            return editType switch
            {
                ClauseEditType.Rewrite =>
                    baseRules +
                    "TASK: Rewrite the clause for clarity and readability.\n" +
                    "RULES:\n" +
                    "- Do NOT change meaning, obligations, or rights.\n" +
                    "- Keep structure as close as possible.\n" +
                    "- Only improve wording and grammar.\n" +
                    "- Risk Level: LOW\n",

                ClauseEditType.Redraft =>
                    baseRules +
                    "TASK: Redraft the clause professionally.\n" +
                    "RULES:\n" +
                    "- Improve clarity, grammar, and structure.\n" +
                    "- Use formal legal drafting style.\n" +
                    "- Do NOT change legal meaning.\n" +
                    "- Risk Level: LOW-MEDIUM\n",

                ClauseEditType.Simplify =>
                    baseRules +
                    "TASK: Rewrite the clause in plain English.\n" +
                    "RULES:\n" +
                    "- Preserve meaning.\n" +
                    "- Use simple, easy-to-understand language.\n" +
                    "- Avoid heavy legal jargon.\n" +
                    "- Risk Level: LOW\n",

                ClauseEditType.Format =>
                    baseRules +
                    "TASK: Improve formatting and structure.\n" +
                    "RULES:\n" +
                    "- Convert to bullets/numbering if helpful.\n" +
                    "- Do NOT change wording meaningfully.\n" +
                    "- Risk Level: LOW\n",

                ClauseEditType.Strengthen =>
                    baseRules +
                    "TASK: Strengthen the clause legally.\n" +
                    "RULES:\n" +
                    "- Increase enforceability and strictness.\n" +
                    "- You MAY adjust obligations.\n" +
                    "- Risk Level: MEDIUM\n",

                ClauseEditType.Weaken =>
                    baseRules +
                    "TASK: Make the clause more flexible.\n" +
                    "RULES:\n" +
                    "- Reduce strictness of obligations.\n" +
                    "- Risk Level: MEDIUM\n",

                ClauseEditType.MakeMutual =>
                    baseRules +
                    "TASK: Make the clause apply equally to both parties.\n" +
                    "- Risk Level: MEDIUM\n",

                ClauseEditType.Modify =>
                    baseRules +
                    "TASK: Modify the clause as requested.\n" +
                    "- You MAY change obligations and meaning.\n" +
                    "- Risk Level: HIGH\n",

                ClauseEditType.AddProtection =>
                    baseRules +
                    "TASK: Add legal protections or safeguards.\n" +
                    "- Introduce additional clauses if needed.\n" +
                    "- Risk Level: HIGH\n",

                ClauseEditType.Transform =>
                    baseRules +
                    "TASK: Transform the clause into another legal form.\n" +
                    "- Risk Level: HIGH\n",

                _ => baseRules
            };
        }

        public async Task<CaseAnalysisResult> SummarizeAsync(string documentText)
        {
            var payload = new
            {
                model = "gpt-5.1",
                messages = new[]
                {
                    new
                    {
                        role = "system",
                        content =
                            "You are an advanced legal AI assistant.\n\n" +
                            "Your task is to analyze the provided legal document and extract structured case intelligence.\n\n" +
                            "IMPORTANT:\n" +
                            "- The document can be ANY type (court case, arbitration, contract, notice, etc.)\n" +
                            "- Extract only what is explicitly supported by the document\n" +
                            "- DO NOT hallucinate\n" +
                            "- Prefer 'Unknown' over guessing\n" +
                            "- Keep summaries concise and meaningful\n\n" +

                            // ✅ These two lines fix the empty arguments problem:
                            "You MUST always call extract_case_intelligence with fully populated arguments.\n" +
                            "If a field has no data, return null for strings, false for booleans, and [] for arrays — NEVER return empty arguments.\n\n" +

                            "Return ONLY via the function call. No explanations."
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
                        name = "extract_case_intelligence",
                        description = "Extract structured legal case intelligence from any legal document.",
                        /*parameters = new
                        {
                            type = "object",
                            properties = new Dictionary<string, object>
                            {
                                ["case_context"] = new
                                {
                                    type = "object",
                                    properties = new Dictionary<string, object>
                                    {
                                        ["category"] = new { type = "string" },
                                        ["subtype"] = new { type = "string" },
                                        ["summary"] = new { type = "string" },
                                        ["parties"] = new
                                        {
                                            type = "array",
                                            items = new
                                            {
                                                type = "object",
                                                properties = new Dictionary<string, object>
                                                {
                                                    ["name"] = new { type = "string" },
                                                    ["role"] = new { type = "string" }
                                                }
                                            }
                                        },
                                        ["jurisdiction"] = new { type = "string" },
                                        ["dates"] = new
                                        {
                                            type = "object",
                                            properties = new Dictionary<string, object>
                                            {
                                                ["filing_date"] = new { type = "string" },
                                                ["key_events"] = new
                                                {
                                                    type = "array",
                                                    items = new { type = "string" }
                                                }
                                            }
                                        }
                                    }
                                },

                                ["dispute"] = new
                                {
                                    type = "object",
                                    properties = new Dictionary<string, object>
                                    {
                                        ["exists"] = new { type = "boolean" },
                                        ["summary"] = new { type = "string" },
                                        ["key_issues"] = new
                                        {
                                            type = "array",
                                            items = new { type = "string" }
                                        }
                                    }
                                },

                                ["claims"] = new
                                {
                                    type = "object",
                                    properties = new Dictionary<string, object>
                                    {
                                        ["exists"] = new { type = "boolean" },
                                        ["items"] = new
                                        {
                                            type = "array",
                                            items = new
                                            {
                                                type = "object",
                                                properties = new Dictionary<string, object>
                                                {
                                                    ["type"] = new { type = "string" },
                                                    ["amount"] = new { type = "string" },
                                                    ["basis"] = new { type = "string" }
                                                }
                                            }
                                        }
                                    }
                                },

                                ["defense"] = new
                                {
                                    type = "object",
                                    properties = new Dictionary<string, object>
                                    {
                                        ["exists"] = new { type = "boolean" },
                                        ["arguments"] = new
                                        {
                                            type = "array",
                                            items = new { type = "string" }
                                        }
                                    }
                                },

                                ["evidence"] = new
                                {
                                    type = "object",
                                    properties = new Dictionary<string, object>
                                    {
                                        ["strength"] = new { type = "string" },
                                        ["key_items"] = new
                                        {
                                            type = "array",
                                            items = new { type = "string" }
                                        },
                                        ["gaps"] = new
                                        {
                                            type = "array",
                                            items = new { type = "string" }
                                        }
                                    }
                                },

                                ["legal_reasoning"] = new
                                {
                                    type = "object",
                                    properties = new Dictionary<string, object>
                                    {
                                        ["applicable_laws"] = new
                                        {
                                            type = "array",
                                            items = new { type = "string" }
                                        },
                                        ["liability_assessment"] = new { type = "string" }
                                    }
                                },

                                ["outcome_assessment"] = new
                                {
                                    type = "object",
                                    properties = new Dictionary<string, object>
                                    {
                                        ["applicable"] = new { type = "boolean" },
                                        ["likely_outcome"] = new { type = "string" },
                                        ["confidence"] = new { type = "number" }
                                    }
                                },

                                ["next_steps"] = new
                                {
                                    type = "object",
                                    properties = new Dictionary<string, object>
                                    {
                                        ["applicable"] = new { type = "boolean" },
                                        ["actions"] = new
                                        {
                                            type = "array",
                                            items = new { type = "string" }
                                        }
                                    }
                                },

                                ["enforcement"] = new
                                {
                                    type = "object",
                                    properties = new Dictionary<string, object>
                                    {
                                        ["applicable"] = new { type = "boolean" },
                                        ["notes"] = new { type = "string" }
                                    }
                                },

                                ["metadata"] = new
                                {
                                    type = "object",
                                    properties = new Dictionary<string, object>
                                    {
                                        ["confidence_score"] = new { type = "number" },
                                        ["missing_information"] = new
                                        {
                                            type = "array",
                                            items = new { type = "string" }
                                        }
                                    }
                                }
                            }
                        }*/
                        parameters = new
                        {
                            type = "object",
                            required = new[] {        // ✅ force all top-level sections
                                "case_context",
                                "dispute",
                                "claims",
                                "defense",
                                "evidence",
                                "legal_reasoning",
                                "outcome_assessment",
                                "next_steps",
                                "enforcement",
                                "metadata"
                            },
                            properties = new Dictionary<string, object>
                            {
                                ["case_context"] = new
                                {
                                    type = "object",
                                    required = new[] { "category", "subtype", "summary", "parties", "jurisdiction", "dates" },
                                    properties = new Dictionary<string, object>
                                    {
                                        ["category"]     = new { type = "string" },
                                        ["subtype"]      = new { type = "string" },
                                        ["summary"]      = new { type = "string" },
                                        ["jurisdiction"] = new { type = "string" },
                                        ["parties"] = new
                                        {
                                            type  = "array",
                                            items = new
                                            {
                                                type     = "object",
                                                required = new[] { "name", "role" },
                                                properties = new Dictionary<string, object>
                                                {
                                                    ["name"] = new { type = "string" },
                                                    ["role"] = new { type = "string" }
                                                }
                                            }
                                        },
                                        ["dates"] = new
                                        {
                                            type     = "object",
                                            required = new[] { "filing_date", "key_events" },
                                            properties = new Dictionary<string, object>
                                            {
                                                ["filing_date"] = new { type = "string" },
                                                ["key_events"]  = new { type = "array", items = new { type = "string" } }
                                            }
                                        }
                                    }
                                },

                                ["dispute"] = new
                                {
                                    type     = "object",
                                    required = new[] { "exists", "summary", "key_issues" },
                                    properties = new Dictionary<string, object>
                                    {
                                        ["exists"]     = new { type = "boolean" },
                                        ["summary"]    = new { type = "string" },
                                        ["key_issues"] = new { type = "array", items = new { type = "string" } }
                                    }
                                },

                                ["claims"] = new
                                {
                                    type     = "object",
                                    required = new[] { "exists", "items" },
                                    properties = new Dictionary<string, object>
                                    {
                                        ["exists"] = new { type = "boolean" },
                                        ["items"]  = new
                                        {
                                            type  = "array",
                                            items = new
                                            {
                                                type     = "object",
                                                required = new[] { "type", "amount", "basis" },
                                                properties = new Dictionary<string, object>
                                                {
                                                    ["type"]   = new { type = "string" },
                                                    ["amount"] = new { type = "string" },
                                                    ["basis"]  = new { type = "string" }
                                                }
                                            }
                                        }
                                    }
                                },

                                ["defense"] = new
                                {
                                    type     = "object",
                                    required = new[] { "exists", "arguments" },
                                    properties = new Dictionary<string, object>
                                    {
                                        ["exists"]    = new { type = "boolean" },
                                        ["arguments"] = new { type = "array", items = new { type = "string" } }
                                    }
                                },

                                ["evidence"] = new
                                {
                                    type     = "object",
                                    required = new[] { "strength", "key_items", "gaps" },
                                    properties = new Dictionary<string, object>
                                    {
                                        ["strength"]  = new { type = "string", @enum = new[] { "Weak", "Medium", "Strong", "Unknown" } },
                                        ["key_items"] = new { type = "array", items = new { type = "string" } },
                                        ["gaps"]      = new { type = "array", items = new { type = "string" } }
                                    }
                                },

                                ["legal_reasoning"] = new
                                {
                                    type     = "object",
                                    required = new[] { "applicable_laws", "liability_assessment" },
                                    properties = new Dictionary<string, object>
                                    {
                                        ["applicable_laws"]     = new { type = "array", items = new { type = "string" } },
                                        ["liability_assessment"] = new { type = "string" }
                                    }
                                },

                                ["outcome_assessment"] = new
                                {
                                    type     = "object",
                                    required = new[] { "applicable", "likely_outcome", "confidence" },
                                    properties = new Dictionary<string, object>
                                    {
                                        ["applicable"]     = new { type = "boolean" },
                                        ["likely_outcome"] = new { type = "string" },
                                        ["confidence"]     = new { type = "number", minimum = 0.0, maximum = 1.0 }
                                    }
                                },

                                ["next_steps"] = new
                                {
                                    type     = "object",
                                    required = new[] { "applicable", "actions" },
                                    properties = new Dictionary<string, object>
                                    {
                                        ["applicable"] = new { type = "boolean" },
                                        ["actions"]    = new { type = "array", items = new { type = "string" } }
                                    }
                                },

                                ["enforcement"] = new
                                {
                                    type     = "object",
                                    required = new[] { "applicable", "notes" },
                                    properties = new Dictionary<string, object>
                                    {
                                        ["applicable"] = new { type = "boolean" },
                                        ["notes"]      = new { type = "string" }
                                    }
                                },

                                ["metadata"] = new
                                {
                                    type     = "object",
                                    required = new[] { "confidence_score", "missing_information" },
                                    properties = new Dictionary<string, object>
                                    {
                                        ["confidence_score"]     = new { type = "number", minimum = 0.0, maximum = 1.0 },
                                        ["missing_information"]  = new { type = "array", items = new { type = "string" } }
                                    }
                                }
                            }
                        }
                    }
                },

                function_call = new { name = "extract_case_intelligence" },
                temperature = 0.2
            };

            string rawJson = await PostOpenAIAsync("chat/completions", payload);

            Console.WriteLine($"OAI Response -> \n {rawJson}");
            
            var caseAnalysisResult = OpenAIResponseParser.ParseResponse<CaseAnalysisResult>(rawJson);

            return caseAnalysisResult;
        }

        public async Task<CaseUIAnalysisResult> GenerateUIJSONAsync(string caseAnalysisResult)
        {
            var payload = new
            {
                model = "gpt-5.1",
                messages = new[]
                {
                    new
                    {
                        role = "system",
                        content =
                            "You are a UI data transformation engine for a legal case intelligence platform.\n\n" +

                            "Your task is to transform raw extracted case JSON (from a legal AI extraction pipeline) " +
                            "into a structured UI rendering payload that drives a React case viewer component.\n\n" +

                            "TRANSFORMATION RULES:\n" +
                            "- Map 'category' to a visual theme: 'contract' → 'teal', 'court_case' → 'blue', 'arbitration' → 'amber'. " +
                            "  If the source category is 'Civil' or does not match exactly, map to 'court_case' / 'blue'.\n" +
                            "- Derive 'confidence_tier' from confidence_score: >0.85 = 'high', 0.65–0.85 = 'medium', <0.65 = 'low'.\n" +
                            "- Derive 'parties_block.variant': 'simple' if ≤2 parties, 'multi' if 3+.\n" +
                            "- Derive 'role_type' for each party: names containing 'Plaintiff', 'Claimant', 'Petitioner', or 'Decree Holder' → 'claimant'; " +
                            "  'Defendant', 'Respondent', 'Judgment Debtor' → 'respondent'; 'Arbitrator', 'Mediator', 'Judge' → 'neutral'; all others → 'third_party'.\n" +
                            "- 'timeline.visible': true if key_events has more than 1 entry, false otherwise.\n" +
                            "- 'timeline.variant': 'timeline_strip' if >1 event, 'date_pair' if only filing date.\n" +
                            "- 'claims.variant': 'structured_table' if all items have amounts, 'mixed_table' if some are missing, 'text_block' if none have amounts.\n" +
                            "- 'defense.display_mode': 'full' if defense.exists=true, 'stub' if false.\n" +
                            "- 'evidence.variant': 'full' if strength is known (not 'Unknown'), 'partial' otherwise.\n" +
                            "- 'evidence alert': 'warning' if strength is Medium or Unknown; 'info' if gaps.length > 2.\n" +
                            "- 'legal_reasoning.variant': 'laws_and_liability' if both applicable_laws and liability_assessment present, 'laws_only' otherwise.\n" +
                            "- 'outcome_assessment.variant': 'with_confidence_meter' if confidence > 0, 'narrative_only' if 0, null if hidden.\n" +
                            "- 'outcome alert': 'warning' if confidence_tier = 'low'.\n" +
                            "- 'enforcement.variant': 'notes_block' for court_case or arbitration; 'mechanisms_block' for contract.\n" +
                            "- 'layout_hints.sidebar_mode': 'full' if ≤3 parties, 'compact' if 4+.\n" +
                            "- 'layout_hints.timeline_position': 'sidebar' if ≤3 events, 'main' if >3.\n" +
                            "- 'layout_hints.claims_position': 'prominent' if court_case or arbitration with monetary amounts, 'secondary' otherwise.\n" +
                            "- 'layout_hints.section_count': count of sections where visible=true.\n" +
                            "- 'footer_flags.completeness_pct': estimate % of expected fields that are populated (0–100 integer).\n" +
                            "- 'filing_date_fmt': human-readable e.g. '19 July 2018'. 'key_events[].date_fmt': human-readable dates.\n" +
                            "- 'claims[].amount_fmt': formatted currency string e.g. '₹13,00,000' or '—' if not specified.\n" +
                            "- 'confidence_pct': Math.round(confidence_score * 100).\n" +
                            "- 'case_id': derive from the subtype or summary if no filename is available.\n\n" +

                            "IMPORTANT:\n" +
                            "- Do NOT hallucinate. Map only what is present in the source JSON.\n" +
                            "- Return ONLY valid JSON via the function call. No explanations, no markdown."
                    },

                    new
                    {
                        role = "user",
                        content = caseAnalysisResult   // <-- pass serialized GENERATED.json content here
                    }
                },

                functions = new[]
                {
                    new
                    {
                        name = "build_ui_payload",
                        description = "Transform raw extracted case JSON into a structured UI rendering payload for the legal case viewer.",
                        parameters = new
                        {
                            type = "object",
                            properties = new Dictionary<string, object>
                            {
                                ["identity"] = new
                                {
                                    type = "object",
                                    properties = new Dictionary<string, object>
                                    {
                                        ["case_id"]          = new { type = "string" },
                                        ["category"]         = new { type = "string", @enum = new[] { "contract", "court_case", "arbitration" } },
                                        ["subtype"]          = new { type = "string" },
                                        ["theme"]            = new { type = "string", @enum = new[] { "teal", "blue", "amber" } },
                                        ["badge_label"]      = new { type = "string" },
                                        ["jurisdiction"]     = new { type = "string" },
                                        ["confidence_score"] = new { type = "number" },
                                        ["confidence_tier"]  = new { type = "string", @enum = new[] { "high", "medium", "low" } }
                                    },
                                    required = new[] { "case_id", "category", "subtype", "theme", "badge_label", "jurisdiction", "confidence_score", "confidence_tier" }
                                },

                                ["parties_block"] = new
                                {
                                    type = "object",
                                    properties = new Dictionary<string, object>
                                    {
                                        ["visible"] = new { type = "boolean" },
                                        ["variant"] = new { type = "string", @enum = new[] { "simple", "multi" } },
                                        ["items"]   = new
                                        {
                                            type  = "array",
                                            items = new
                                            {
                                                type = "object",
                                                properties = new Dictionary<string, object>
                                                {
                                                    ["name"]      = new { type = "string" },
                                                    ["role"]      = new { type = "string" },
                                                    ["role_type"] = new { type = "string", @enum = new[] { "claimant", "respondent", "neutral", "third_party" } }
                                                },
                                                required = new[] { "name", "role", "role_type" }
                                            }
                                        }
                                    },
                                    required = new[] { "visible", "variant", "items" }
                                },

                                ["section_manifest"] = new
                                {
                                    type  = "array",
                                    items = new
                                    {
                                        type = "object",
                                        properties = new Dictionary<string, object>
                                        {
                                            ["id"]           = new { type = "string" },
                                            ["title"]        = new { type = "string" },
                                            ["visible"]      = new { type = "boolean" },
                                            ["display_mode"] = new { type = "string" },
                                            ["variant"]      = new { type = "string" },
                                            ["alert"]        = new
                                            {
                                                type = "object",
                                                properties = new Dictionary<string, object>
                                                {
                                                    ["type"]    = new { type = "string" },
                                                    ["message"] = new { type = "string" }
                                                }
                                            }
                                        },
                                        required = new[] { "id", "title", "visible", "display_mode" }
                                    }
                                },

                                ["data_bindings"] = new
                                {
                                    type = "object",
                                    properties = new Dictionary<string, object>
                                    {
                                        ["summary_text"]     = new { type = "string" },
                                        ["dispute_summary"]  = new { type = "string" },
                                        ["filing_date_fmt"]  = new { type = "string" },
                                        ["key_events"] = new
                                        {
                                            type  = "array",
                                            items = new
                                            {
                                                type = "object",
                                                properties = new Dictionary<string, object>
                                                {
                                                    ["date_fmt"] = new { type = "string" },
                                                    ["label"]    = new { type = "string" }
                                                },
                                                required = new[] { "date_fmt", "label" }
                                            }
                                        },
                                        ["claims"] = new
                                        {
                                            type  = "array",
                                            items = new
                                            {
                                                type = "object",
                                                properties = new Dictionary<string, object>
                                                {
                                                    ["type"]       = new { type = "string" },
                                                    ["amount_fmt"] = new { type = "string" },
                                                    ["basis"]      = new { type = "string" }
                                                },
                                                required = new[] { "type", "amount_fmt", "basis" }
                                            }
                                        },
                                        ["defense_args"]     = new { type = "array", items = new { type = "string" } },
                                        ["evidence_items"]   = new { type = "array", items = new { type = "string" } },
                                        ["evidence_gaps"]    = new { type = "array", items = new { type = "string" } },
                                        ["evidence_strength"]= new { type = "string", @enum = new[] { "Strong", "Medium", "Unknown" } },
                                        ["applicable_laws"]  = new { type = "array", items = new { type = "string" } },
                                        ["liability_text"]   = new { type = "string" },
                                        ["outcome_text"]     = new { type = "string" },
                                        ["confidence_pct"]   = new { type = "integer" },
                                        ["next_actions"]     = new { type = "array", items = new { type = "string" } },
                                        ["enforcement_notes"]= new { type = "string" },
                                        ["missing_fields"]   = new { type = "array", items = new { type = "string" } }
                                    }
                                },

                                ["footer_flags"] = new
                                {
                                    type = "object",
                                    properties = new Dictionary<string, object>
                                    {
                                        ["has_missing_data"]   = new { type = "boolean" },
                                        ["missing_items"]      = new { type = "array", items = new { type = "string" } },
                                        ["completeness_pct"]   = new { type = "integer" },
                                        ["show_disclaimer"]    = new { type = "boolean" }
                                    },
                                    required = new[] { "has_missing_data", "missing_items", "completeness_pct", "show_disclaimer" }
                                },

                                ["layout_hints"] = new
                                {
                                    type = "object",
                                    properties = new Dictionary<string, object>
                                    {
                                        ["sidebar_mode"]       = new { type = "string", @enum = new[] { "full", "compact" } },
                                        ["timeline_position"]  = new { type = "string", @enum = new[] { "sidebar", "main" } },
                                        ["claims_position"]    = new { type = "string", @enum = new[] { "prominent", "secondary" } },
                                        ["section_count"]      = new { type = "integer" }
                                    },
                                    required = new[] { "sidebar_mode", "timeline_position", "claims_position", "section_count" }
                                }
                            },
                            required = new[] { "identity", "parties_block", "section_manifest", "data_bindings", "footer_flags", "layout_hints" }
                        }
                    }
                },

                function_call = new { name = "build_ui_payload" },
                temperature = 0.1
            };

            string rawJson = await PostOpenAIAsync("chat/completions", payload);

            var caseUIAnalysisResult = OpenAIResponseParser.ParseResponse<CaseUIAnalysisResult>(rawJson);

            return caseUIAnalysisResult;
        }
    }
}

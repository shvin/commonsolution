using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace CS.Base.Domain.Case
{
    // ── Root ─────────────────────────────────────────────────────────────────────
    public class CaseAnalysisResult
    {
        [JsonPropertyName("case_context")]
        public CaseContext? CaseContext { get; set; }

        [JsonPropertyName("dispute")]
        public Dispute? Dispute { get; set; }

        [JsonPropertyName("claims")]
        public Claims? Claims { get; set; }

        [JsonPropertyName("defense")]
        public Defense? Defense { get; set; }

        [JsonPropertyName("evidence")]
        public Evidence? Evidence { get; set; }

        [JsonPropertyName("legal_reasoning")]
        public LegalReasoning? LegalReasoning { get; set; }

        [JsonPropertyName("outcome_assessment")]
        public OutcomeAssessment? OutcomeAssessment { get; set; }

        [JsonPropertyName("next_steps")]
        public NextSteps? NextSteps { get; set; }

        [JsonPropertyName("enforcement")]
        public Enforcement? Enforcement { get; set; }

        [JsonPropertyName("metadata")]
        public AnalysisMetadata? Metadata { get; set; }
    }

    // ── case_context ──────────────────────────────────────────────────────────────
    public class CaseContext
    {
        [JsonPropertyName("category")]
        public string? Category { get; set; }          // COURT_CASE, ARBITRATION, etc.

        [JsonPropertyName("subtype")]
        public string? Subtype { get; set; }           // Civil Suit, Writ Petition, etc.

        [JsonPropertyName("summary")]
        public string? Summary { get; set; }

        [JsonPropertyName("parties")]
        public List<CaseParty>? Parties { get; set; }

        [JsonPropertyName("jurisdiction")]
        public string? Jurisdiction { get; set; }

        [JsonPropertyName("dates")]
        public CaseDates? Dates { get; set; }
    }

    public class CaseParty
    {
        [JsonPropertyName("name")]
        public string? Name { get; set; }

        [JsonPropertyName("role")]
        public string? Role { get; set; }              // Claimant, Petitioner, Defendant, etc.
    }

    public class CaseDates
    {
        [JsonPropertyName("filing_date")]
        public string? FilingDate { get; set; }

        [JsonPropertyName("key_events")]
        public List<string>? KeyEvents { get; set; }
    }

    // ── dispute ───────────────────────────────────────────────────────────────────
    public class Dispute
    {
        [JsonPropertyName("exists")]
        public bool Exists { get; set; }

        [JsonPropertyName("summary")]
        public string? Summary { get; set; }

        [JsonPropertyName("key_issues")]
        public List<string>? KeyIssues { get; set; }
    }

    // ── claims ────────────────────────────────────────────────────────────────────
    public class Claims
    {
        [JsonPropertyName("exists")]
        public bool Exists { get; set; }

        [JsonPropertyName("items")]
        public List<ClaimItem>? Items { get; set; }
    }

    public class ClaimItem
    {
        [JsonPropertyName("type")]
        public string? Type { get; set; }              // Monetary, Relief, etc.

        [JsonPropertyName("amount")]
        public string? Amount { get; set; }

        [JsonPropertyName("basis")]
        public string? Basis { get; set; }
    }

    // ── defense ───────────────────────────────────────────────────────────────────
    public class Defense
    {
        [JsonPropertyName("exists")]
        public bool Exists { get; set; }

        [JsonPropertyName("arguments")]
        public List<string>? Arguments { get; set; }
    }

    // ── evidence ──────────────────────────────────────────────────────────────────
    public class Evidence
    {
        [JsonPropertyName("strength")]
        public string? Strength { get; set; }          // Weak, Medium, Strong, Unknown

        [JsonPropertyName("key_items")]
        public List<string>? KeyItems { get; set; }

        [JsonPropertyName("gaps")]
        public List<string>? Gaps { get; set; }
    }

    // ── legal_reasoning ───────────────────────────────────────────────────────────
    public class LegalReasoning
    {
        [JsonPropertyName("applicable_laws")]
        public List<string>? ApplicableLaws { get; set; }

        [JsonPropertyName("liability_assessment")]
        public string? LiabilityAssessment { get; set; }
    }

    // ── outcome_assessment ────────────────────────────────────────────────────────
    public class OutcomeAssessment
    {
        [JsonPropertyName("applicable")]
        public bool Applicable { get; set; }

        [JsonPropertyName("likely_outcome")]
        public string? LikelyOutcome { get; set; }

        [JsonPropertyName("confidence")]
        public double Confidence { get; set; }         // 0.0 – 1.0
    }

    // ── next_steps ────────────────────────────────────────────────────────────────
    public class NextSteps
    {
        [JsonPropertyName("applicable")]
        public bool Applicable { get; set; }

        [JsonPropertyName("actions")]
        public List<string>? Actions { get; set; }
    }

    // ── enforcement ───────────────────────────────────────────────────────────────
    public class Enforcement
    {
        [JsonPropertyName("applicable")]
        public bool Applicable { get; set; }

        [JsonPropertyName("notes")]
        public string? Notes { get; set; }
    }

    // ── metadata ──────────────────────────────────────────────────────────────────
    public class AnalysisMetadata
    {
        [JsonPropertyName("confidence_score")]
        public double ConfidenceScore { get; set; }    // 0.0 – 1.0

        [JsonPropertyName("missing_information")]
        public List<string>? MissingInformation { get; set; }
    }
    public class KeyEventBinding
    {
        [JsonPropertyName("DateFmt")]
        public string DateFmt { get; set; } = string.Empty;

        [JsonPropertyName("Label")]
        public string Label { get; set; } = string.Empty;
    }

    public class ClaimBinding
    {
        [JsonPropertyName("Type")]
        public string Type { get; set; } = string.Empty;

        [JsonPropertyName("AmountFmt")]
        public string AmountFmt { get; set; } = string.Empty;

        [JsonPropertyName("Basis")]
        public string Basis { get; set; } = string.Empty;
    }
}

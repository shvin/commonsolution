using System.Collections.Generic;
using System.Text.Json.Serialization;

// ─── Root ────────────────────────────────────────────────────────────────────

public class CaseUIAnalysisResult
{
    [JsonPropertyName("identity")]
    public CaseIdentity Identity { get; set; } = new();

    [JsonPropertyName("parties_block")]
    public PartiesBlock PartiesBlock { get; set; } = new();

    [JsonPropertyName("section_manifest")]
    public List<SectionManifestEntry> SectionManifest { get; set; } = new();

    [JsonPropertyName("data_bindings")]
    public DataBindings DataBindings { get; set; } = new();

    [JsonPropertyName("footer_flags")]
    public FooterFlags FooterFlags { get; set; } = new();

    [JsonPropertyName("layout_hints")]
    public LayoutHints LayoutHints { get; set; } = new();
}

// ─── Identity ────────────────────────────────────────────────────────────────

public class CaseIdentity
{
    [JsonPropertyName("case_id")]
    public string CaseId { get; set; } = "";

    /// <summary>One of: "contract" | "court_case" | "arbitration"</summary>
    [JsonPropertyName("category")]
    public string Category { get; set; } = "";

    [JsonPropertyName("subtype")]
    public string Subtype { get; set; } = "";

    /// <summary>One of: "teal" | "blue" | "amber"</summary>
    [JsonPropertyName("theme")]
    public string Theme { get; set; } = "blue";

    [JsonPropertyName("badge_label")]
    public string BadgeLabel { get; set; } = "";

    [JsonPropertyName("jurisdiction")]
    public string Jurisdiction { get; set; } = "";

    /// <summary>Float 0.0–1.0</summary>
    [JsonPropertyName("confidence_score")]
    public double ConfidenceScore { get; set; } = 0.0;

    /// <summary>One of: "high" | "medium" | "low"</summary>
    [JsonPropertyName("confidence_tier")]
    public string ConfidenceTier { get; set; } = "low";
}

// ─── Parties ─────────────────────────────────────────────────────────────────

public class PartiesBlock
{
    [JsonPropertyName("visible")]
    public bool Visible { get; set; } = false;

    /// <summary>One of: "simple" (≤2 parties) | "multi" (3+)</summary>
    [JsonPropertyName("variant")]
    public string Variant { get; set; } = "simple";

    [JsonPropertyName("items")]
    public List<PartyItem> Items { get; set; } = new();
}

public class PartyItem
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("role")]
    public string Role { get; set; } = "";

    /// <summary>One of: "claimant" | "respondent" | "neutral" | "third_party"</summary>
    [JsonPropertyName("role_type")]
    public string RoleType { get; set; } = "neutral";
}

// ─── Section Manifest ────────────────────────────────────────────────────────

public class SectionManifestEntry
{
    /// <summary>
    /// One of: "overview" | "timeline" | "claims" | "defense" |
    ///         "evidence" | "legal_reasoning" | "outcome_assessment" |
    ///         "next_steps" | "enforcement"
    /// </summary>
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("title")]
    public string Title { get; set; } = "";

    [JsonPropertyName("visible")]
    public bool Visible { get; set; } = false;

    /// <summary>One of: "full" | "stub" | "hidden"</summary>
    [JsonPropertyName("display_mode")]
    public string DisplayMode { get; set; } = "hidden";

    /// <summary>Section-specific variant string; null when hidden</summary>
    [JsonPropertyName("variant")]
    public string Variant { get; set; } = "";

    /// <summary>Null when no alert applies</summary>
    [JsonPropertyName("alert")]
    public SectionAlert Alert { get; set; } = new();
}

public class SectionAlert
{
    /// <summary>One of: "danger" | "warning" | "info" | null</summary>
    [JsonPropertyName("type")]
    public string Type { get; set; } = "";

    [JsonPropertyName("message")]
    public string Message { get; set; } = "";
}

// ─── Data Bindings ───────────────────────────────────────────────────────────

public class DataBindings
{
    [JsonPropertyName("summary_text")]
    public string SummaryText { get; set; } = "";

    /// <summary>Null if dispute.exists = false</summary>
    [JsonPropertyName("dispute_summary")]
    public string DisputeSummary { get; set; } = "";

    /// <summary>Human-readable e.g. "19 July 2018"</summary>
    [JsonPropertyName("filing_date_fmt")]
    public string FilingDateFmt { get; set; } = "";

    [JsonPropertyName("key_events")]
    public List<KeyEvent> KeyEvents { get; set; } = new();

    [JsonPropertyName("claims")]
    public List<ClaimItem> Claims { get; set; } = new();

    [JsonPropertyName("defense_args")]
    public List<string> DefenseArgs { get; set; } = new();

    [JsonPropertyName("evidence_items")]
    public List<string> EvidenceItems { get; set; } = new();

    [JsonPropertyName("evidence_gaps")]
    public List<string> EvidenceGaps { get; set; }

    /// <summary>One of: "Strong" | "Medium" | "Unknown"</summary>
    [JsonPropertyName("evidence_strength")]
    public string EvidenceStrength { get; set; } = "Unknown";

    [JsonPropertyName("applicable_laws")]
    public List<string> ApplicableLaws { get; set; } = new();

    [JsonPropertyName("liability_text")]
    public string LiabilityText { get; set; } = "";

    /// <summary>Null if outcome not applicable</summary>
    [JsonPropertyName("outcome_text")]
    public string OutcomeText { get; set; } = "";

    /// <summary>Integer 0–100 derived from confidence_score * 100</summary>
    [JsonPropertyName("confidence_pct")]
    public int ConfidencePct { get; set; } = 0;

    [JsonPropertyName("next_actions")]
    public List<string> NextActions { get; set; } = new();

    /// <summary>Null if enforcement not applicable</summary>
    [JsonPropertyName("enforcement_notes")]
    public string EnforcementNotes { get; set; } = "";

    [JsonPropertyName("missing_fields")]
    public List<string> MissingFields { get; set; } = new();
}

public class KeyEvent
{
    /// <summary>Human-readable e.g. "13 April 2021" or "Aug–Sep 2022"</summary>
    [JsonPropertyName("date_fmt")]
    public string DateFmt { get; set; }

    [JsonPropertyName("label")]
    public string Label { get; set; }
}

public class ClaimItem
{
    [JsonPropertyName("type")]
    public string Type { get; set; }

    /// <summary>Formatted e.g. "₹13,00,000" or "—" if unspecified</summary>
    [JsonPropertyName("amount_fmt")]
    public string AmountFmt { get; set; }

    [JsonPropertyName("basis")]
    public string Basis { get; set; }
}

// ─── Footer Flags ─────────────────────────────────────────────────────────────

public class FooterFlags
{
    [JsonPropertyName("has_missing_data")]
    public bool HasMissingData { get; set; } = false;

    [JsonPropertyName("missing_items")]
    public List<string> MissingItems { get; set; } = new();

    /// <summary>Integer 0–100</summary>
    [JsonPropertyName("completeness_pct")]
    public int CompletenessPct { get; set; } = 0;

    /// <summary>Always true — AI disclaimer always shown</summary>
    [JsonPropertyName("show_disclaimer")]
    public bool ShowDisclaimer { get; set; } = true;
}

// ─── Layout Hints ─────────────────────────────────────────────────────────────

public class LayoutHints
{
    /// <summary>One of: "full" (≤3 parties) | "compact" (4+)</summary>
    [JsonPropertyName("sidebar_mode")]
    public string SidebarMode { get; set; } = "full";

    /// <summary>One of: "sidebar" (≤3 events) | "main" (4+)</summary>
    [JsonPropertyName("timeline_position")]
    public string TimelinePosition { get; set; } = "sidebar";

    /// <summary>One of: "prominent" | "secondary"</summary>
    [JsonPropertyName("claims_position")]
    public string ClaimsPosition { get; set; } = "secondary";

    /// <summary>Count of sections where visible = true</summary>
    [JsonPropertyName("section_count")]
    public int SectionCount { get; set; } = 0;
}

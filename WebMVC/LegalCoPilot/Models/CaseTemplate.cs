// Models/CaseTemplate.cs
// ─────────────────────────────────────────────────────────────────────────────
// Mirrors the UI-template JSON schema exactly.
// Deserialise with:
//   var t = JsonSerializer.Deserialize<CaseTemplate>(json, JsonOptions.Default);
// ─────────────────────────────────────────────────────────────────────────────

using System.Text.Json.Serialization;

namespace LegalCoPilot.Models;

// ── Root ─────────────────────────────────────────────────────────────────────

public sealed class CaseTemplate
{
    public Identity Identity { get; init; } = new();
    public PartiesBlock PartiesBlock { get; init; } = new();
    public List<Section> SectionManifest { get; init; } = [];
    public DataBindings DataBindings { get; init; } = new();
    public FooterFlags FooterFlags { get; init; } = new();
    public LayoutHints? LayoutHints { get; init; }
}

// ── Identity ─────────────────────────────────────────────────────────────────

public sealed class Identity
{
    public string CaseId { get; init; } = "";
    public string Category { get; init; } = "";
    public string Subtype { get; init; } = "";
    public string Theme { get; init; } = "blue";
    public string BadgeLabel { get; init; } = "";
    public string Jurisdiction { get; init; } = "";
    public double ConfidenceScore { get; init; }
    public string ConfidenceTier { get; init; } = "high";
}

// ── Parties ──────────────────────────────────────────────────────────────────

public sealed class PartiesBlock
{
    public bool Visible { get; init; } = true;
    public string Variant { get; init; } = "simple";
    public List<Party> Items { get; init; } = [];
}

public sealed class Party
{
    public string Name { get; init; } = "";
    public string Role { get; init; } = "";
    public string RoleType { get; init; } = "neutral";
}

// ── Section manifest ─────────────────────────────────────────────────────────

public sealed class Section
{
    public string Id { get; init; } = "";
    public string Title { get; init; } = "";
    public bool Visible { get; init; } = true;
    public string DisplayMode { get; init; } = "full";
    public string Variant { get; init; } = "";
    public Alert? Alert { get; init; }
}

public sealed class Alert
{
    public string Type { get; init; } = "info";
    public string Message { get; init; } = "";
}

// ── Data bindings ─────────────────────────────────────────────────────────────

public sealed class DataBindings
{
    public string SummaryText { get; init; } = "";
    public string DisputeSummary { get; init; } = "";
    public string FilingDateFmt { get; init; } = "";
    public List<KeyEvent> KeyEvents { get; init; } = [];
    public List<Claim> Claims { get; init; } = [];
    public List<string> DefenseArgs { get; init; } = [];
    public List<string> EvidenceItems { get; init; } = [];
    public List<string> EvidenceGaps { get; init; } = [];
    public string EvidenceStrength { get; init; } = "";
    public List<string> ApplicableLaws { get; init; } = [];
    public string LiabilityText { get; init; } = "";
    public string OutcomeText { get; init; } = "";
    public int ConfidencePct { get; init; }
    public List<string> NextActions { get; init; } = [];
    public string EnforcementNotes { get; init; } = "";
    public List<string> MissingFields { get; init; } = [];
}

public sealed class KeyEvent
{
    public string DateFmt { get; init; } = "";
    public string Label { get; init; } = "";
}

public sealed class Claim
{
    public string Type { get; init; } = "";
    public string AmountFmt { get; init; } = "";
    public string Basis { get; init; } = "";
}

// ── Footer flags ─────────────────────────────────────────────────────────────

public sealed class FooterFlags
{
    public bool HasMissingData { get; init; }
    public List<string> MissingItems { get; init; } = [];
    public int CompletenessPct { get; init; }
    public bool ShowDisclaimer { get; init; }
}

// ── Layout hints (optional) ───────────────────────────────────────────────────

public sealed class LayoutHints
{
    public string SidebarMode { get; init; } = "full";
    public int SectionCount { get; init; }
    public string ClaimsPosition { get; init; } = "standard";
}

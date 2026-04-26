// Models/CaseDetailViewModel.cs
// ─────────────────────────────────────────────────────────────────────────────
// The enriched view-model that the Razor view and partial bind against.
// Created by CaseTemplateService.BuildViewModel().
// ─────────────────────────────────────────────────────────────────────────────

namespace LegalCoPilot.Models;

public sealed class CaseDetailViewModel
{
    // ── Raw template data ─────────────────────────────────────────────────────
    public Identity      Identity        { get; init; } = new();
    public PartiesBlock  PartiesBlock    { get; init; } = new();
    public List<Section> SectionManifest { get; init; } = [];
    public DataBindings  DataBindings    { get; init; } = new();
    public FooterFlags   FooterFlags     { get; init; } = new();

    // ── Derived: theme palette ────────────────────────────────────────────────
    public ThemePalette Theme { get; init; } = ThemePalette.Blue;

    // ── Derived: display helpers ──────────────────────────────────────────────

    /// <summary>"Paddy Hospitality v. Yammy Food &amp; Beverages LLP &amp; Ors."</summary>
    public string PartiesTitle { get; init; } = "";

    /// <summary>Capitalised tier: "High", "Medium", "Low"</summary>
    public string ConfidenceTierLabel { get; init; } = "";

    /// <summary>CSS class suffix: "strong" | "medium" | "weak"</summary>
    public string EvidenceStrengthClass { get; init; } = "";

    /// <summary>Icon character: "●" for strong, "◐" otherwise</summary>
    public string EvidenceStrengthIcon { get; init; } = "";

    /// <summary>Number of evidence_items in the template</summary>
    public int EvidenceCount { get; init; }

    /// <summary>Claims enriched with HasAmount flag for the view</summary>
    public List<ClaimViewModel> Claims { get; init; } = [];

    // ── Convenience: look up a section alert by section id ────────────────────
    public Alert? GetAlert(string sectionId) =>
        SectionManifest.FirstOrDefault(s => s.Id == sectionId)?.Alert;

    public bool IsSectionVisible(string sectionId)
    {
        var sec = SectionManifest.FirstOrDefault(s => s.Id == sectionId);
        return sec is null || sec.Visible; // default visible if not in manifest
    }
}

// ── Per-claim view-model ──────────────────────────────────────────────────────

public sealed class ClaimViewModel
{
    public string Type      { get; init; } = "";
    public string AmountFmt { get; init; } = "";
    public string Basis     { get; init; } = "";
    public bool   HasAmount { get; init; }
}

// ── Theme palette ─────────────────────────────────────────────────────────────

public sealed class ThemePalette
{
    // ── Named presets ─────────────────────────────────────────────────────────
    public static readonly ThemePalette Blue = new()
    {
        Theme          = "#1d4ed8", ThemeLight    = "#eff6ff", ThemeMid      = "#3b82f6",
        ThemeDark      = "#1e3a8a", BodyBg        = "#f5f7fb", Border        = "#dde4ef",
        Text           = "#0f1a2e", Muted         = "#556070", MiniBarBg     = "#e0e8f5",
        MiniBarGrad    = "linear-gradient(90deg,#1d4ed8,#60a5fa)",
        EvBlockBg      = "#f5f7fb", ClaimsThBg    = "#f5f7fb", DisputeBg     = "#f5f8ff",
        BadgeRefBg     = "#eef2ff", LawTagBg      = "#eef2ff", LawTagBorder  = "#c7d2fe",
        LawTagColor    = "#1e3a8a", LiabilityBg   = "#f5f8ff", OutcomeBg     = "#f5f7fb",
        NotesBg        = "#f5f7fb", FooterBg      = "#eff4ff", FooterBorder  = "#c7d7f5",
        CompBarBg      = "#c7d7f5", FooterColor   = "#1e3a8a", TabHoverBorder= "#c7d7f5",
        TabShadow      = "rgba(29,78,216,0.28)",               CardTitleBg   = "#fafbfd",
    };

    public static readonly ThemePalette Amber = new()
    {
        Theme          = "#b45309", ThemeLight    = "#fef3c7", ThemeMid      = "#d97706",
        ThemeDark      = "#78350f", BodyBg        = "#faf8f5", Border        = "#e8e0d4",
        Text           = "#1a1208", Muted         = "#6b5e4c", MiniBarBg     = "#f0ebe3",
        MiniBarGrad    = "linear-gradient(90deg,#b45309,#fbbf24)",
        EvBlockBg      = "#f9f6f1", ClaimsThBg    = "#f9f6f1", DisputeBg     = "#faf7f3",
        BadgeRefBg     = "#f3ede4", LawTagBg      = "#f3ede4", LawTagBorder  = "#e5d5c0",
        LawTagColor    = "#78350f", LiabilityBg   = "#faf7f3", OutcomeBg     = "#f9f6f1",
        NotesBg        = "#f9f6f1", FooterBg      = "#fdf8ef", FooterBorder  = "#f0e5cc",
        CompBarBg      = "#f0e5cc", FooterColor   = "#92400e", TabHoverBorder= "#f0ddb0",
        TabShadow      = "rgba(180,83,9,0.30)",                CardTitleBg   = "#fdfcfa",
    };

    public static readonly ThemePalette Teal = new()
    {
        Theme          = "#0d9488", ThemeLight    = "#f0fdfa", ThemeMid      = "#14b8a6",
        ThemeDark      = "#134e4a", BodyBg        = "#f5fafa", Border        = "#d0e9e7",
        Text           = "#0f1f1e", Muted         = "#4b6665", MiniBarBg     = "#d0e9e7",
        MiniBarGrad    = "linear-gradient(90deg,#0d9488,#2dd4bf)",
        EvBlockBg      = "#f0fdfa", ClaimsThBg    = "#f0fdfa", DisputeBg     = "#f0fdfa",
        BadgeRefBg     = "#ccfbf1", LawTagBg      = "#ccfbf1", LawTagBorder  = "#99f6e4",
        LawTagColor    = "#134e4a", LiabilityBg   = "#f0fdfa", OutcomeBg     = "#f0fdfa",
        NotesBg        = "#f0fdfa", FooterBg      = "#f0fdfa", FooterBorder  = "#99f6e4",
        CompBarBg      = "#99f6e4", FooterColor   = "#0f766e", TabHoverBorder= "#99f6e4",
        TabShadow      = "rgba(13,148,136,0.28)",              CardTitleBg   = "#f9fffe",
    };

    public static ThemePalette FromName(string? name) => (name ?? "blue").ToLowerInvariant() switch
    {
        "amber" => Amber,
        "teal"  => Teal,
        _       => Blue,
    };

    // ── Properties ────────────────────────────────────────────────────────────
    public string Theme           { get; init; } = "";
    public string ThemeLight      { get; init; } = "";
    public string ThemeMid        { get; init; } = "";
    public string ThemeDark       { get; init; } = "";
    public string BodyBg          { get; init; } = "";
    public string Border          { get; init; } = "";
    public string Text            { get; init; } = "";
    public string Muted           { get; init; } = "";
    public string MiniBarBg       { get; init; } = "";
    public string MiniBarGrad     { get; init; } = "";
    public string EvBlockBg       { get; init; } = "";
    public string ClaimsThBg      { get; init; } = "";
    public string DisputeBg       { get; init; } = "";
    public string BadgeRefBg      { get; init; } = "";
    public string LawTagBg        { get; init; } = "";
    public string LawTagBorder    { get; init; } = "";
    public string LawTagColor     { get; init; } = "";
    public string LiabilityBg     { get; init; } = "";
    public string OutcomeBg       { get; init; } = "";
    public string NotesBg         { get; init; } = "";
    public string FooterBg        { get; init; } = "";
    public string FooterBorder    { get; init; } = "";
    public string CompBarBg       { get; init; } = "";
    public string FooterColor     { get; init; } = "";
    public string TabHoverBorder  { get; init; } = "";
    public string TabShadow       { get; init; } = "";
    public string CardTitleBg     { get; init; } = "";
}

// Services/CaseTemplateService.cs
// ─────────────────────────────────────────────────────────────────────────────
// Loads a UI-template JSON file (or JSON string) and returns a fully
// enriched CaseDetailViewModel ready for the Razor view.
//
// Register in Program.cs:
//   builder.Services.AddScoped<CaseTemplateService>();
// ─────────────────────────────────────────────────────────────────────────────

using System.Text.Json;
using LegalCoPilot.Models;

namespace MyLexPilot.Services;

public sealed class CaseTemplateService
{
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    // ── Load from a file path ─────────────────────────────────────────────────

    /// <summary>
    /// Reads a UI-template JSON file from disk and returns a view-model.
    /// Throws FileNotFoundException if the path does not exist.
    /// </summary>
    public async Task<CaseDetailViewModel> LoadFromFileAsync(string jsonFilePath)
    {
        var json = await File.ReadAllTextAsync(jsonFilePath);
        return BuildViewModel(json);
    }
    public async Task<CaseDetailViewModel> LoadFromStreamAsync(Stream stream)
    {
        var raw = await JsonSerializer.DeserializeAsync<CaseTemplate>(stream, JsonOpts)
                  ?? throw new InvalidOperationException(
                      "Failed to deserialise case template JSON from stream.");

        return BuildViewModelFromTemplate(raw);
    }
    // ── Load from a raw JSON string ───────────────────────────────────────────

    /// <summary>
    /// Deserialises a raw JSON string and returns a view-model.
    /// Useful when the JSON comes from a database column or an API response.
    /// </summary>
    public CaseDetailViewModel BuildViewModel(string json)
    {
        var raw = JsonSerializer.Deserialize<CaseTemplate>(json, JsonOpts)
                  ?? throw new InvalidOperationException("Failed to deserialise case template JSON.");

        return BuildViewModelFromTemplate(raw);
    }

    // ── Build from an already-deserialised template ───────────────────────────

    public CaseDetailViewModel BuildViewModelFromTemplate(CaseTemplate raw)
    {
        var id  = raw.Identity;
        var db  = raw.DataBindings;
        var ff  = raw.FooterFlags;
        var pb  = raw.PartiesBlock;

        // Theme
        var theme = ThemePalette.FromName(id.Theme);

        // Parties title: "A v. B v. C"
        var partiesTitle = string.Join(" v. ", pb.Items.Select(p => p.Name));

        // Confidence tier label: "High" / "Medium" / "Low"
        var tierLabel = string.IsNullOrWhiteSpace(id.ConfidenceTier) ? "N/A"
            : char.ToUpper(id.ConfidenceTier[0]) + id.ConfidenceTier[1..].ToLower();

        // Evidence strength
        var strength = (db.EvidenceStrength ?? "").ToLowerInvariant();
        var evClass  = strength switch { "strong" => "strong", "medium" => "medium", _ => "weak" };
        var evIcon   = strength == "strong" ? "●" : "◐";

        // Claims with HasAmount
        var claims = db.Claims.Select(c => new ClaimViewModel
        {
            Type      = c.Type,
            AmountFmt = c.AmountFmt,
            Basis     = c.Basis,
            HasAmount = !string.IsNullOrWhiteSpace(c.AmountFmt) && c.AmountFmt != "—",
        }).ToList();

        return new CaseDetailViewModel
        {
            Identity        = id,
            PartiesBlock    = pb,
            SectionManifest = raw.SectionManifest,
            DataBindings    = db,
            FooterFlags     = ff,
            Theme           = theme,
            PartiesTitle    = partiesTitle,
            ConfidenceTierLabel    = tierLabel,
            EvidenceStrengthClass  = evClass,
            EvidenceStrengthIcon   = evIcon,
            EvidenceCount          = db.EvidenceItems.Count,
            Claims                 = claims,
        };
    }
}

namespace CS.WebMVC.Shared.AppSidebar.Models;

/// <summary>
/// Configuration for the WebShell sidebar navigation component.
/// Register via <c>services.AddWebShell(options =&gt; { … })</c> in Program.cs.
/// </summary>
public class WebShellOptions
{
    // ── Branding ─────────────────────────────────────────────────────────────

    /// <summary>Application name shown in the sidebar brand area.</summary>
    public string AppName { get; set; } = "App";

    /// <summary>Subtitle / tagline shown below the app name in the brand area.</summary>
    public string AppTagLine { get; set; } = "";

    /// <summary>
    /// Inner SVG markup rendered inside the brand icon circle
    /// (16×16 wrapper, viewBox="0 0 100 100").
    /// </summary>
    public string AppIconSvg { get; set; } = "";

    // ── Navigation ────────────────────────────────────────────────────────────

    /// <summary>
    /// Ordered list of navigation sections. Each section has a label and
    /// one or more <see cref="NavItem"/>s.
    /// </summary>
    public List<NavSection> NavSections { get; set; } = new();

    // ── User defaults ─────────────────────────────────────────────────────────
    // Per-request values come from ViewData and take precedence; these are
    // fallbacks for when the controller does not set ViewData explicitly.

    /// <summary>Fallback user display name (ViewData["UserName"] overrides).</summary>
    public string DefaultUserName { get; set; } = "";

    /// <summary>Fallback user email address (ViewData["UserEmail"] overrides).</summary>
    public string DefaultUserEmail { get; set; } = "";

    /// <summary>Fallback organisation/plan name (ViewData["OrgName"] overrides).</summary>
    public string DefaultOrgName { get; set; } = "";

    /// <summary>
    /// Fallback two-letter avatar initials (ViewData["UserInitials"] overrides).
    /// Derived from DefaultUserName when left empty.
    /// </summary>
    public string DefaultUserInitials { get; set; } = "";

    // ── Simulated auth (dev / demo only) ─────────────────────────────────────

    /// <summary>
    /// When <c>true</c> a role-switcher widget is rendered at the bottom of
    /// the sidebar. Use only in development / demo environments — never in
    /// production.
    /// </summary>
    public bool ShowRoleSwitcher { get; set; } = false;

    /// <summary>
    /// Role names surfaced in the sidebar role-switcher dropdown.
    /// Only relevant when <see cref="ShowRoleSwitcher"/> is <c>true</c>.
    /// </summary>
    public List<string> SimulatedRoles { get; set; } = new();
}

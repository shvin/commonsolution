namespace CS.WebMVC.Shared.AppSidebar.Models;

/// <summary>
/// Represents a single navigation link or button in the WebShell sidebar.
/// </summary>
public class NavItem
{
    /// <summary>Display label shown next to the icon.</summary>
    public string Label { get; set; } = "";

    /// <summary>
    /// Inner SVG markup (path/circle/rect elements) rendered inside a
    /// 15×15 viewBox="0 0 24 24" SVG wrapper.
    /// </summary>
    public string IconSvg { get; set; } = "";

    /// <summary>
    /// Navigation URL. When non-empty the item renders as an anchor tag;
    /// when empty it renders as a plain button (no navigation).
    /// </summary>
    public string Href { get; set; } = "";

    /// <summary>
    /// Key that matches <c>ViewData["ActiveNav"]</c> to highlight this item
    /// as active. Leave empty for non-routable items (e.g. search, customize).
    /// </summary>
    public string NavKey { get; set; } = "";

    /// <summary>
    /// Role names that may see this nav item. An empty array means the item
    /// is visible to all users regardless of role (no restriction).
    /// If the authenticated user holds ANY of the listed roles the item is shown.
    /// </summary>
    /// <remarks>
    /// These are matched via <c>User.IsInRole()</c> in the sidebar partial.
    /// With <c>UseWebShellSimulatedAuth()</c> the role comes from the
    /// "webshell-demo-role" cookie; in production it comes from the real
    /// <see cref="System.Security.Claims.ClaimsPrincipal"/> set by your IDP.
    /// </remarks>
    public string[] AllowedRoles { get; set; } = [];

    /// <summary>
    /// Short description of what this agent/tool does.
    /// Displayed on the Agents landing page card.
    /// </summary>
    public string Description { get; set; } = "";
}

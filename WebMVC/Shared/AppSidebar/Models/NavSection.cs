namespace CS.WebMVC.Shared.AppSidebar.Models;

/// <summary>
/// A labelled group of <see cref="NavItem"/>s displayed in the WebShell sidebar.
/// </summary>
public class NavSection
{
    /// <summary>Section header label (e.g. "Chat", "Tools", "Discover").</summary>
    public string Label { get; set; } = "";

    /// <summary>Ordered list of navigation items within this section.</summary>
    public List<NavItem> Items { get; set; } = new();
}

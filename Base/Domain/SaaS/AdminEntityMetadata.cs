using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.SaaS
{
    public class AdminEntityMetadata
    {
        public string EntityName { get; set; } = default!;
        public string PartitionKey { get; set; } = default!;
        public bool IsTenantScoped { get; set; }
        public string DisplayProperty { get; set; } = default!;
        public string IconCss { get; set; } = "far fa-circle";
        public List<AdminField> Fields { get; set; } = new();
        public List<AdminRowAction> RowActions { get; set; } = new();
    }

    public class AdminField
    {
        public string Property { get; set; } = default!;
        public string Label { get; set; } = default!;
        public string InputType { get; set; } = "text"; // text, checkbox, date
        public bool Required { get; set; }
        public bool ReadOnly { get; set; }
        public bool Hidden { get; set; } = false;
        public string? Formatter { get; set; }
        public IEnumerable<string>? Options { get; set; }
        
        // UI behavior
        public bool Visible { get; set; } = true;      // 👈 main switch
        public bool Searchable { get; set; } = true;
        public bool Sortable { get; set; } = true;

        // Optional
        public string? Width { get; set; }
    }
    public class AdminRowAction
    {
        public string Label { get; set; } = "";
        public string TargetArea { get; set; } = "Admin";
        public string TargetController { get; set; } = "";
        public string TargetAction { get; set; } = "Index";

        public string SourceField { get; set; } = "";
        public string QueryParam { get; set; } = "";

        // optional UX
        public string CssClass { get; set; } = "dropdown-item";
        public string Icon { get; set; } = ""; // optional (later)
    }
}

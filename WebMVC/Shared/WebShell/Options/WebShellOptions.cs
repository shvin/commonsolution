using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WebShell.Options
{
    public class WebShellOptions
    {
        public string AppName { get; set; } = "SaaS App";
        public string PortalName { get; set; } = "";
        public string LogoUrl { get; set; } = "/_content/MyCompany.WebShell/images/logo.png";
        public string ThemeColor { get; set; } = "#0d6efd";
        public bool ShowEnvironmentBadge { get; set; } = true;
    }
}

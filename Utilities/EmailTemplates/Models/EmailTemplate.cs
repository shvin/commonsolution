using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Utilities.EmailTemplates.Models
{
    public class EmailTemplate
    {
        public string Name { get; set; } = string.Empty;
        public string LanguageCode { get; set; } = "en";
        public string Subject { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty; // Razor markup
        public string Category { get; set; } = string.Empty;
        public bool Enabled { get; set; } = true;
    }
}

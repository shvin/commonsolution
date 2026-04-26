using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Infrastructure.SendGrid.Models
{
    public class EmailEnvelope
    {
        public List<string> To { get; set; } = new();
        public string From { get; set; } = string.Empty;
        public List<string>? Cc { get; set; }
        public List<string>? Bcc { get; set; }
        public string Subject { get; set; } = string.Empty;
        public string HtmlBody { get; set; } = string.Empty;
        public string? TextBody { get; set; }
        //public List<EmailAttachment>? Attachments { get; set; }
        public Dictionary<string, string>? Headers { get; set; }
        public List<string>? Tags { get; set; }
        public Dictionary<string, string>? Metadata { get; set; }
    }

}

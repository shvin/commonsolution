using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.Claim
{
    public class EmailTemplate
    {
        public string TemplateId { get; set; } = string.Empty;
        public string Subject { get; set; } = string.Empty;
        public string BodyHtml { get; set; } = string.Empty;
        public string RecipientType { get; set; } = string.Empty; // Claimant | Insured | Witness | Other
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.SendGrid
{
    public class EmailRequestBase
    {
        public string ToEmailId { get; set; } = string.Empty;
        public string FromEmailId { get; set; } = string.Empty;
        public string EmailSubject { get; set; } = string.Empty;
        public dynamic EmailData { get; set; }
    }
}

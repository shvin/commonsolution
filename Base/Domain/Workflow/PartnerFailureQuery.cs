using CS.Base.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.Workflow
{
    public class PartnerFailureQuery
    {
        public string PartnerId { get; set; } = default!;
        public FailureStatus Status { get; set; } = FailureStatus.Pending;
        public int Limit { get; set; } = 50;
        public string? Cursor { get; set; }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain
{
    public class KpiDto
    {
        public string tenantId { get; set; } = default!;
        public string publicId { get; set; } = default!;
        public string domain { get; set; } = default!;
        public string kpiName { get; set; } = default!;
        public string desc { get; set; } = default!;
        public string valueType { get; set; } = default!;
        public string valueDescription { get; set; } = default!;
        public string notes { get; set; } = default!;
        public string reasoning { get; set; } = default!;
        public bool isBoolean { get; set; }
        public string createdBy { get; set; } = "system";
    }
}

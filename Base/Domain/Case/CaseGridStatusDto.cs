using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.Case
{
    public class CaseGridStatusDto
    {
        public string Code { get; init; } = default!;
        public string Label { get; init; } = default!;
        public string BadgeClass { get; init; } = default!;
        public string? Icon { get; init; }
    }
}

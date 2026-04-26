using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Enums
{
    public enum CaseSource
    {
        [Description("Legal Document")]
        Document = 1,
        [Description("Manually Created")]
        Manual = 2,
        [Description("Legal Document")]
        Uploaded = 3
    }
}

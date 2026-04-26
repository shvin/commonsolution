using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CS.Base.Domain.Llm;

namespace CS.Base.Interfaces.Llm
{
    public interface IAIExecutionContextAccessor
    {
        AIExecutionContext? Current { get; set; }
    }
}

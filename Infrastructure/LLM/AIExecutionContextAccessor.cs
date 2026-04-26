using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using CS.Base.Domain.Llm;
using CS.Base.Interfaces.Llm;

namespace CS.Infrastructure.LLM
{
    public class AIExecutionContextAccessor : IAIExecutionContextAccessor
    {
        private static readonly AsyncLocal<AIExecutionContext?> _current = new();

        public AIExecutionContext? Current
        {
            get => _current.Value;
            set => _current.Value = value;
        }
    }
}

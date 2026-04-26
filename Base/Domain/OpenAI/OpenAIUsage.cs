using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.OpenAI
{
    public sealed class OpenAIUsage
    {
        public int PromptTokens { get; init; }

        public int CachedPromptTokens { get; init; }

        public int CompletionTokens { get; init; }

        public int TotalTokens => PromptTokens + CompletionTokens;
    }
}

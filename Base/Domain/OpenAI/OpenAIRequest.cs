using CS.Base.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.OpenAI
{
    public sealed class OpenAIRequest
    {
        public OpenAIRequestKind Kind { get; init; }

        public string Model { get; init; } = default!;
        public double? Temperature { get; init; }

        // Chat / Function
        public object? Messages { get; init; }
        public object? Functions { get; init; }
        public object? FunctionCall { get; init; }

        // Embeddings
        public string? Input { get; init; }

        // For logging / cost attribution
        public string LogicalOperation { get; init; } = default!;
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.Llm
{
    public class SourceSnippet
    {
        public string? Text { get; set; }
        public int? Page { get; set; }
    }

    public class EvidenceValue<T>
    {
        public T? Value { get; set; }
        public string? Notes { get; set; }
    }

    public class ExtractedField<T>
    {
        public EvidenceValue<T> Value { get; set; } = new();
        public double Confidence { get; set; }
        public SourceSnippet SourceSnippet { get; set; } = new();
    }
}

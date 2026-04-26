using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Interfaces.DocumentAI
{
    public interface IDocumentAnalysisResult
    {
        int TotalUnits { get; }
        int TextUnits { get; }
        int EmptyUnits { get; }
    }
}

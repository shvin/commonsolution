using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.DocumentAnalysis
{
    public class DocumentAnalysisResult
    {
        public int TotalUnits { get; }
        public int TextUnits { get; }
        public int EmptyUnits { get; }
    }
}

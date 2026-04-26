using CS.Base.Domain.DocumentAnalysis;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.PDF
{
    public class PdfAnalysisResult : DocumentAnalysisResult
    {
        public int TotalPages { get; set; }
        public int TextPages { get; set; }
        public int EmptyTextPages { get; set; }

        public float PctEmptyTextPages =>
            TotalPages == 0 ? 0 : (float)EmptyTextPages / TotalPages;

        public int TotalUnits => TotalPages;
        public int TextUnits => TextPages;
        public int EmptyUnits => EmptyTextPages;
    }
}

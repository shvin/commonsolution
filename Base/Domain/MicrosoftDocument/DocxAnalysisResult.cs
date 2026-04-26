using CS.Base.Domain.DocumentAnalysis;
using CS.Base.Domain.DocumentExtraction;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.MicrosoftDocument
{
    public class DocxAnalysisResult: DocumentAnalysisResult
    {
        /* Design notes
         * Why Blocks instead of Pages?
         * Because in DOCX the closest equivalent to a page is: Paragraph OR Table
         */
        public int TotalBlocks { get; set; }
        public int TextBlocks { get; set; }
        public int EmptyBlocks { get; set; }

        public int TableCount { get; set; }

        public int TotalUnits => TotalBlocks;
        public int TextUnits => TextBlocks;
        public int EmptyUnits => EmptyBlocks;
    }
}

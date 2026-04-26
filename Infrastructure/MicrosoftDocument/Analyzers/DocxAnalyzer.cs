using CS.Base.Domain.DocumentAnalysis;
using CS.Base.Domain.MicrosoftDocument;
using CS.Base.Enums;
using CS.Base.Interfaces.DocumentAnalysis;
using CS.Infra.MicrosoftDocument.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Infra.MicrosoftDocument.Analyzers
{
    public class DocxAnalyzer : IDocumentAnalyzer
    {
        public bool CanHandle(DocumentType documentType)
        => documentType == DocumentType.Word;

        public DocumentAnalysisResult Analyze(Stream stream)
        {
            DocumentAnalysisResult docxAnalysisResult = AnalyzeDocxFast.Check(stream);
            return docxAnalysisResult;
        }
    }
}

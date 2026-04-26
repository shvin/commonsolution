using CS.Base.Enums;
using CS.Base.Interfaces.DocumentAnalysis;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.DocumentAI.Factory
{
    public class DocumentAnalyzerFactory : IDocumentAnalyzerFactory
    {
        private readonly IEnumerable<IDocumentAnalyzer> _analyzers;

        public DocumentAnalyzerFactory(IEnumerable<IDocumentAnalyzer> analyzers)
        {
            _analyzers = analyzers;
        }

        /*public IDocumentAnalyzer GetAnalyzer(string extension)
        {
            var analyzer = _analyzers
                .FirstOrDefault(a => a.CanHandle(extension));

            if (analyzer == null)
                throw new NotSupportedException($"No analyzer for {extension}");

            return analyzer;
        }*/
        public IDocumentAnalyzer GetAnalyzer(DocumentType documentType)
        {
            var analyzer = _analyzers
                .FirstOrDefault(a => a.CanHandle(documentType));

            if (analyzer == null)
                throw new NotSupportedException(
                    $"No analyzer registered for {documentType}");

            return analyzer;
        }
    }
}

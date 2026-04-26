using CS.Base.Domain.MicrosoftDocument;
using CS.Base.Domain.MicrosoftDocument.Word;
using CS.Base.Domain.OpenXML;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Interfaces.OpenXML
{
    public interface IDocumentParser
    {
        List<DocumentNode> Parse(string filePath);
        List<ParagraphInfo> ParseParagraphs(string filePath);
        DocumentModel ParseDocument(string filePath);
        List<DocumentNode> ParseDocStream(Stream inputStream);
        DocumentModel ParseDocumentStream(Stream inputStream, string filePath);
    }
}

using CS.Base.Domain.MicrosoftDocument.Word;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ListItem = CS.Base.Domain.MicrosoftDocument.Word.ListItem;
using TableCell = CS.Base.Domain.MicrosoftDocument.Word.TableCell;
using TableRow = CS.Base.Domain.MicrosoftDocument.Word.TableRow;

namespace CS.Infra.OpenXML.Helpers
{
    public class ParserContext
    {
        public WordprocessingDocument Document { get; }

        public NumberingDefinitionsPart NumberingPart { get; }

        public StyleDefinitionsPart StylesPart { get; }

        public ParserContext(WordprocessingDocument doc)
        {
            Document = doc;
            NumberingPart = doc.MainDocumentPart.NumberingDefinitionsPart;
            StylesPart = doc.MainDocumentPart.StyleDefinitionsPart;
        }
    }
}

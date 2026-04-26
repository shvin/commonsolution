using CS.Base.Interfaces.DocumentExtraction;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Interfaces.MicrosoftDocument
{
    // This allows later DOCX-specific enhancements (tables, headers, etc.)
    public interface IDocxExtractionStrategy : IDocumentExtractionStrategy
    {
    }
}

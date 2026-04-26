using CS.Base.Domain.DocumentAI.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Interfaces.DocumentExtraction
{
    public interface IDocumentExtractionServiceFactory
    {
        IDocumentExtractionService GetService(string provider);
    }
}

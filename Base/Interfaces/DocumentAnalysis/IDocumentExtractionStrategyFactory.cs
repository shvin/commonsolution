using CS.Base.Domain.DocumentAI.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Interfaces.DocumentAnalysis
{
    public interface IDocumentExtractionStrategyFactory
    {
        IDocumentExtractionService GetService(string provider);
    }
}

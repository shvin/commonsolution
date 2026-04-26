using CS.Base.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Interfaces.DocumentPreProcessing
{
    public interface IDocumentPreProcessorFactory
    {
        IDocumentPreProcessor Get(DocumentType documentType);
    }
}

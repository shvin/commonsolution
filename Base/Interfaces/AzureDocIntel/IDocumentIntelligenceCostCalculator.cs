using CS.Base.Domain.AzureDocIntel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Interfaces.AzureDocIntel
{
    public interface IDocumentIntelligenceCostCalculator
    {
        double Calculate(DocumentIntelligenceUsageContext context);
    }
}

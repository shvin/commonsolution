using CS.Base.Domain.MicrosoftDocument;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Interfaces.OpenXML
{
    public interface IClauseTreeBuilder
    {
        List<Clause> BuildTree(List<Clause> flatClauses);
    }
}

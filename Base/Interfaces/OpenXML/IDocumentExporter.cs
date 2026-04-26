using CS.Base.Domain.OpenXML;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Interfaces.OpenXML
{
    public interface IDocumentExporter
    {
        void Export(string originalFilePath, List<DocumentNode> nodes, string outputPath);
    }
}

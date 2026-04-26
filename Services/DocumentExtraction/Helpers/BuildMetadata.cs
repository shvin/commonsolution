using CS.Base.Domain.DocumentExtraction;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.DocumentExtraction.Helpers
{
    public static class BuildMetadata
    {
        public static DocumentMetadata Run(string blobPath, string fileName, string provider, Func<string, Task<Stream>> loader)
        {
            return new DocumentMetadata(blobPath, fileName, provider, loader);
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Interfaces.Storage
{
    public interface ISasTokenService
    {
        Task<string?> GenerateReadSasUrlAsync(string path, string fileName, TimeSpan expiresIn);
    }
}

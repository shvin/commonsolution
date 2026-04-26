using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Interfaces.Chunking
{
    public interface ITokenizer
    {
        int CountTokens(string text);
        int GetIndexByTokenCount(string text, int tokenCount, out string processedText);
    }
}

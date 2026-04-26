using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Infra.OpenAI.Interfaces
{
    public interface IOpenAIEmbeddingClient
    {
        Task<float[]> GetEmbeddingAsync(string input);
    }
}

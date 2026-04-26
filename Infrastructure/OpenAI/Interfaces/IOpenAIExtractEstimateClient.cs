using CS.Base.Domain.Claim;
using CS.Infra.OpenAI.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Infra.OpenAI.Interfaces
{
    public interface IOpenAIExtractEstimateClient
    {
        Task<ExtractedEstimate> ExtractEstimateFromDocumentTextAsync(string documentText);
    }
}

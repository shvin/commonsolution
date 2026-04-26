using CS.Base.Domain.ClassificationAI;
using CS.Infra.OpenAI.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Infra.OpenAI.Interfaces
{
    public interface IOpenAIExtractCaseClient
    {
        Task<ExtractedCase> ExtractCaseFromDocumentTextAsync(string documentText);
    }
}
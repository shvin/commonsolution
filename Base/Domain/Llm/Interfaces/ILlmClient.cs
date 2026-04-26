using CS.Base.Domain.Llm.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.Llm.Interfaces
{
    public interface ILlmClient
    {
        Task<LlmResponse> ChatAsync(LlmRequest request, CancellationToken ct);
    }
}

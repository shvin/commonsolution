using CS.Base.Domain.OpenAI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Interfaces.OpenAI
{
    public interface IOpenAIUsageTracker
    {
        Task TrackAsync(OpenAIUsageContext context);
        Task TrackAsync(OpenAIStreamingUsageContext context);
    }
}

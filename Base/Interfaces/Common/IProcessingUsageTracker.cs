using CS.Base.Domain.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Interfaces.Common
{
    public interface IProcessingUsageTracker
    {
        Task TrackAsync(ProcessingUsageLogDto log);
    }
}

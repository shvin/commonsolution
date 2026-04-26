using CS.Base.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.Messaging
{
    public record JobStatusChangedEvent(string JobId, JobStatus Status, int? ProgressPercent, string Message);
}

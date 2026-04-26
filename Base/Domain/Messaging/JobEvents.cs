using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.Messaging
{
    public record JobAcceptedEvent(string JobId, string TenantId, string UserId, string Title);

    public record JobProgressEvent(string JobId, int Percent, string Message);

    public record JobCompletedEvent(string JobId, bool Success);
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Interfaces.Messaging
{
    public interface IEventBus
    {
        Task PublishAsync<T>(T @event);
    }
}

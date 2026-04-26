using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Interfaces.Messaging
{
    public interface IEventHandler<T>
    {
        Task HandleAsync(T @event);
    }
}

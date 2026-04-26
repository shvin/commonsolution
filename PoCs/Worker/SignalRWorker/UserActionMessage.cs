using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SignalRWorker
{
    public class UserActionMessage
    {
        public string UserId { get; set; }
        public string ConnectionId { get; set; }
        public string Action { get; set; }
        public string Payload { get; set; }
    }
}

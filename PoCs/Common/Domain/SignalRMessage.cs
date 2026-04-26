using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain
{
    public class SignalRMessage
    {
        public string ConnectionId { get; set; }
        public string Target { get; set; }
        public object Arguments { get; set; }
    }

}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Exceptions
{
    public class StorageException : Exception
    {
        public StorageException(string message, Exception inner) : base(message, inner) { }
    }
}

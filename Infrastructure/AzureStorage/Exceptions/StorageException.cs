using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Infra.AzureStorage.Exceptions
{
    public class StorageException : Exception
    {
        public StorageException(string message, Exception inner) : base(message, inner) { }
    }
}

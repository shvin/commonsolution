using CS.Base.Interfaces.Storage;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Infra.AzureStorage.Interfaces
{
    public interface IStorageServiceFactory
    {
        IStorageService GetStorageService();
    }
}

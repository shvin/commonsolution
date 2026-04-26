using CS.Base.Interfaces.Storage;
using CS.Infra.AzureStorage.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Infra.AzureStorage.Factory
{
    public class StorageServiceFactory : IStorageServiceFactory
    {
        private readonly IStorageService _resolvedService;

        public StorageServiceFactory(IStorageService resolvedService)
        {
            _resolvedService = resolvedService;
        }

        public IStorageService GetStorageService() => _resolvedService;
    }

}

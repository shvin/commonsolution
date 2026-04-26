using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Interfaces.AzureTableStorage
{
    public interface IAdminEntity
    {
        string GetDisplayName();
        string GetPartitionKey();
        string GetRowKey();
        string GetPublicId();
    }
}

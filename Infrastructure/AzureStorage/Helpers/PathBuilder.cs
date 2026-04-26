using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Infra.AzureStorage.Helpers
{
    public static class PathBuilder
    {
        public static string Build(string tenantId, string bu, string appName, string? subDir)
        {
            return Path.Combine(tenantId, bu, appName, subDir ?? "").Replace("\\", "/");
        }
    }
}

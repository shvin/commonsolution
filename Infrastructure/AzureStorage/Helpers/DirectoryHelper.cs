using Azure.Storage.Files.Shares;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Infra.AzureStorage.Helpers
{
    public static class DirectoryHelper
    {
        public static async Task<ShareDirectoryClient> EnsureFileSharePathAsync(ShareClient shareClient, string path)
        {
            var segments = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
            ShareDirectoryClient current = shareClient.GetRootDirectoryClient();

            foreach (var segment in segments)
            {
                current = current.GetSubdirectoryClient(segment);
                await current.CreateIfNotExistsAsync();
            }

            return current;
        }

        public static Task<string> EnsureBlobPathAsync(string path)
        {
            // No real folder creation in Blob Storage — just normalize
            return Task.FromResult(path.Trim('/').Replace("\\", "/"));
        }
    }
}

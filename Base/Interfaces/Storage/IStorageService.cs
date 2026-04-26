using CS.Base.Domain.AzureStorage;
using CS.Base.Domain.DocumentPreProcessing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Interfaces.Storage
{
    public interface IStorageService
    {
        Task UploadFileAsync(string path, string fileName, Stream stream, IDictionary<string, string>? metadata = null);
        Task<Stream?> DownloadFileAsync(string path, string fileName);
        Task<Stream?> DownloadFileAsync(string filePathName);
        Task<byte[]> DownloadFileBytesAsync(string path, string fileName);
        Task<bool> DeleteFileAsync(string path, string fileName);
        Task<bool> FileExistsAsync(string path, string fileName);
        Task<IList<string>> ListFilesAsync(string path);
        Task<string?> DownloadToBase64Async(string path, string fileName);
        Task<string?> GetPublicFileUrlAsync(string path, string fileName, TimeSpan expiresIn);
        Task<UploadSasResult> GenerateUploadSasAsync(string path, string fileName, TimeSpan expiresIn, IDictionary<string, string>? metadata = null);
    }
}

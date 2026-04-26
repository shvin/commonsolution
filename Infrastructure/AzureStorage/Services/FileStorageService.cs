using Azure;
using Azure.Storage.Files.Shares;
using Azure.Storage.Files.Shares.Models;
using Azure.Storage.Sas;
using CS.Base.Interfaces.Storage;
using CS.Base.Exceptions;
using CS.Infra.AzureStorage.Helpers;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CS.Base.Domain.DocumentPreProcessing;
using CS.Base.Domain.AzureStorage;

namespace CS.Infra.AzureStorage.Services
{
    public class FileStorageService : IStorageService
    {
        private readonly ShareClient _shareClient;
        private readonly ILogger<FileStorageService> _logger;

        public FileStorageService(string connectionString, string shareName, ILogger<FileStorageService> logger)
        {
            _shareClient = new ShareClient(connectionString, shareName);
            _logger = logger;
            _shareClient.CreateIfNotExists();
        }

        public async Task UploadFileAsync(string path, string fileName, Stream stream, IDictionary<string, string>? metadata = null)
        {
            try
            {
                var directory = await DirectoryHelper.EnsureFileSharePathAsync(_shareClient, path);
                await directory.CreateIfNotExistsAsync();

                var fileClient = directory.GetFileClient(fileName);

                _logger.LogInformation("Uploading file to Azure File Share at path: {FullPath}", $"{path}/{fileName}");

                var progressHandler = new Progress<long>(bytesUploaded =>
                {
                    double percent = (double)bytesUploaded / stream.Length * 100;
                    _logger.LogDebug("Upload progress: {Percent:0.00}%", percent);
                });

                var options = new ShareFileUploadOptions
                {
                    ProgressHandler = progressHandler
                };

                await fileClient.CreateAsync(stream.Length);
                stream.Position = 0;
                await fileClient.UploadAsync(stream, options);

                if (metadata != null && metadata.Any())
                {
                    await fileClient.SetMetadataAsync(metadata);
                }
            }
            catch (RequestFailedException ex) when (ex.ErrorCode == "ParentNotFound")
            {
                _logger.LogError(ex, "Upload failed: parent path not found for {Path}/{File}", path, fileName);
                throw new StorageException("Upload failed: parent directory does not exist.", ex);
            }
            catch (RequestFailedException ex) when (ex.ErrorCode == "AuthenticationFailed")
            {
                _logger.LogError(ex, "Upload failed: authentication failed.");
                throw new StorageException("Authentication with Azure Storage failed.", ex);
            }
            catch (RequestFailedException ex)
            {
                _logger.LogError(ex, "Azure RequestFailedException: {ErrorCode} - {Message}", ex.ErrorCode, ex.Message);
                throw new StorageException($"Azure error: {ex.ErrorCode}", ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to upload file to Azure File Share at {Path}/{FileName}", path, fileName);
                throw;
            }
        }

        public async Task<Stream?> DownloadFileAsync(string path, string fileName)
        {
            try
            {
                var directory = _shareClient.GetDirectoryClient(path);
                var fileClient = directory.GetFileClient(fileName);

                if (await fileClient.ExistsAsync())
                {
                    return await fileClient.OpenReadAsync();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Download failed for {Path}/{FileName}", path, fileName);
            }

            return null;
        }

        public async Task<bool> DeleteFileAsync(string path, string fileName)
        {
            try
            {
                var directory = _shareClient.GetDirectoryClient(path);
                var fileClient = directory.GetFileClient(fileName);

                if (await fileClient.ExistsAsync())
                {
                    var result = await fileClient.DeleteIfExistsAsync();
                    return result.Value;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Delete failed for {Path}/{FileName}", path, fileName);
            }

            return false;
        }

        public async Task<bool> FileExistsAsync(string path, string fileName)
        {
            try
            {
                var directory = _shareClient.GetDirectoryClient(path);
                var fileClient = directory.GetFileClient(fileName);
                return await fileClient.ExistsAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Exists check failed for {Path}/{FileName}", path, fileName);
                return false;
            }
        }

        public async Task<IList<string>> ListFilesAsync(string path)
        {
            var files = new List<string>();
            try
            {
                var directory = _shareClient.GetDirectoryClient(path);

                await foreach (ShareFileItem item in directory.GetFilesAndDirectoriesAsync())
                {
                    if (!item.IsDirectory)
                        files.Add(item.Name);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Listing files failed for {Path}", path);
            }

            return files;
        }

        public async Task<string?> DownloadToBase64Async(string path, string fileName)
        {
            var stream = await DownloadFileAsync(path, fileName);
            if (stream == null) return null;

            using var ms = new MemoryStream();
            await stream.CopyToAsync(ms);
            return Convert.ToBase64String(ms.ToArray());
        }

        public async Task<string?> GetPublicFileUrlAsync(string path, string fileName, TimeSpan expiresIn)
        {
            return "";
        }

        public Task<Stream?> DownloadFileAsync(string filePathName)
        {
            throw new NotImplementedException();
        }

        public Task<byte[]> DownloadFileBytesAsync(string path, string fileName)
        {
            throw new NotImplementedException();
        }

        public Task<string> SaveDocumentBatchesAsync(string saaSTenantId, string documentPublicId, string uploadedBy, List<DocumentBatch> documentBatches)
        {
            throw new NotImplementedException();
        }

        public Task<UploadSasResult> GenerateUploadSasAsync(string path, string fileName, TimeSpan expiresIn, IDictionary<string, string>? metadata = null)
        {
            throw new NotImplementedException();
        }
    }
}

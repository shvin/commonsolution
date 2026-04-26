using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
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
using System.Diagnostics;
using CS.Base.Domain.DocumentPreProcessing;
using CS.Infrastructure.AzureTableStorage.Interfaces;
using CS.Base.Domain.AzureStorage;

namespace CS.Infra.AzureStorage.Services
{
    public class BlobStorageService : IStorageService
    {
        private readonly BlobContainerClient _containerClient;
        private readonly ILogger<BlobStorageService> _logger;
        public BlobStorageService(string connectionString, string containerName, ILogger<BlobStorageService> logger)
        {
            _containerClient = new BlobContainerClient(connectionString, containerName);
            _logger = logger;
            _containerClient.CreateIfNotExists(PublicAccessType.None);
        }
        public async Task UploadFileAsync(string path, string fileName, Stream stream, IDictionary<string, string>? metadata = null)
        {
            try
            {
                var sw = Stopwatch.StartNew();
                var fullPath = await DirectoryHelper.EnsureBlobPathAsync(path); // Consistent interface
                //Console.WriteLine($"[EnsureBlobPathAsync] {sw.ElapsedMilliseconds} ms");

                sw.Restart();
                string blobPath = $"{fullPath}/{fileName}".Replace("\\", "/");
                var blobClient = _containerClient.GetBlobClient(blobPath);
                //Console.WriteLine($"[GetBlobClient] {sw.ElapsedMilliseconds} ms");

                sw.Restart();
                await blobClient.UploadAsync(stream, overwrite: true);
                //Console.WriteLine($"[UploadAsync] {sw.ElapsedMilliseconds} ms");

                if (metadata != null)
                {
                    await blobClient.SetMetadataAsync(metadata);
                }

                //_logger.LogInformation("Blob uploaded: {Path}", blobPath);
            }
            catch (RequestFailedException ex) when (ex.ErrorCode == BlobErrorCode.ContainerNotFound.ToString())
            {
                _logger.LogError(ex, "Blob upload failed: container not found.");
                throw new StorageException("The specified blob container does not exist.", ex);
            }
            catch (RequestFailedException ex) when (ex.ErrorCode == BlobErrorCode.AuthenticationFailed.ToString())
            {
                _logger.LogError(ex, "Blob upload failed: authentication failed.");
                throw new StorageException("Authentication with Azure Blob Storage failed.", ex);
            }
            catch (RequestFailedException ex)
            {
                _logger.LogError(ex, "Azure Blob RequestFailedException: {ErrorCode} - {Message}", ex.ErrorCode, ex.Message);
                throw new StorageException($"Azure Blob error: {ex.ErrorCode}", ex);
            }
            catch (IOException ex)
            {
                _logger.LogError(ex, "IO error during blob upload.");
                throw new StorageException("IO error occurred while accessing the file stream.", ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error in blob upload.");
                throw new StorageException("Unexpected error occurred in BlobStorageService.", ex);
            }
        }
        public async Task<Stream?> DownloadFileAsync(string path, string fileName)
        {
            try
            {
                string blobPath = $"{path}/{fileName}".Replace("\\", "/");
                var blobClient = _containerClient.GetBlobClient(blobPath);

                if (await blobClient.ExistsAsync())
                {
                    var download = await blobClient.OpenReadAsync();
                    return download;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Download failed for {Path}/{FileName}", path, fileName);
            }

            return null;
        }
        public async Task<Stream?> DownloadFileAsync(string filePathName)
        {
            try
            {
                string blobPath = $"{filePathName}".Replace("\\", "/");
                var blobClient = _containerClient.GetBlobClient(blobPath);

                if (await blobClient.ExistsAsync())
                {
                    var download = await blobClient.OpenReadAsync();
                    return download;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Download failed for {FilePathName}", filePathName);
            }

            return null;
        }
        public async Task<byte[]> DownloadFileBytesAsync(string path, string fileName)
        {
            string blobPath = $"{path}/{fileName}".Replace("\\", "/");
            var blobClient = _containerClient.GetBlobClient(blobPath);

            try
            {
                if (await blobClient.ExistsAsync())
                {
                    using var ms = new MemoryStream();
                    await blobClient.DownloadToAsync(ms);
                    return ms.ToArray();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Download failed for {Path}/{FileName}", path, fileName);
            }

            return Array.Empty<byte>(); // safer than null
        }
        public async Task<bool> DeleteFileAsync(string path, string fileName)
        {
            string blobPath = $"{path}/{fileName}".Replace("\\", "/");
            var blobClient = _containerClient.GetBlobClient(blobPath);
            var result = await blobClient.DeleteIfExistsAsync();
            return result.Value;
        }
        public async Task<bool> FileExistsAsync(string path, string fileName)
        {
            string blobPath = $"{path}/{fileName}".Replace("\\", "/");
            var blobClient = _containerClient.GetBlobClient(blobPath);
            return await blobClient.ExistsAsync();
        }
        public async Task<IList<string>> ListFilesAsync(string path)
        {
            var result = new List<string>();

            await foreach (BlobItem blob in _containerClient.GetBlobsAsync(prefix: path))
            {
                result.Add(blob.Name);
            }

            return result;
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
            var blobPath = $"{path}/{fileName}".Replace("\\", "/");
            var blobClient = _containerClient.GetBlobClient(blobPath);

            if (!await blobClient.ExistsAsync()) return null;

            if (!_containerClient.CanGenerateSasUri)
                throw new InvalidOperationException("SAS generation not supported for this Blob client");

            var sasBuilder = new BlobSasBuilder
            {
                BlobContainerName = _containerClient.Name,
                BlobName = blobPath,
                Resource = "b",
                ExpiresOn = DateTimeOffset.UtcNow.Add(expiresIn)
            };

            sasBuilder.SetPermissions(BlobSasPermissions.Read);

            var sasUri = blobClient.GenerateSasUri(sasBuilder);
            return sasUri.ToString();
        }
        public async Task<UploadSasResult> GenerateUploadSasAsync(string path, string fileName, TimeSpan expiresIn, IDictionary<string, string>? metadata = null)
        {
            try
            {
                var sw = Stopwatch.StartNew();

                var fullPath = await DirectoryHelper.EnsureBlobPathAsync(path);

                string safeFileName = Sanitize(fileName);

                string blobPath =
                    $"{fullPath}/{Guid.NewGuid()}_{safeFileName}"
                    .Replace("\\", "/");

                var blobClient = _containerClient.GetBlobClient($"{fullPath}/{fileName}");

                if (!_containerClient.CanGenerateSasUri)
                    throw new Exception("SAS generation not supported for this Blob client.");

                var sasBuilder = new BlobSasBuilder
                {
                    BlobContainerName = _containerClient.Name,
                    BlobName = $"{fullPath}/{fileName}",
                    Resource = "b",
                    StartsOn = DateTimeOffset.UtcNow.AddMinutes(-10),
                    ExpiresOn = DateTimeOffset.UtcNow.Add(expiresIn)
                };

                // Upload-only permissions
                sasBuilder.SetPermissions(
                    BlobSasPermissions.Create |
                    BlobSasPermissions.Write
                );

                var sasUri = blobClient.GenerateSasUri(sasBuilder);

                return new UploadSasResult(
                    BlobPath: blobPath,
                    UploadUrl: sasUri.ToString(),
                    ExpiresOn: sasBuilder.ExpiresOn
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Failed to generate upload SAS for {Path}/{FileName}",
                    path,
                    fileName);

                throw new StorageException(
                    "Failed to generate upload SAS.", ex);
            }
        }
        private static string Sanitize(string fileName)
        {
            foreach (var c in Path.GetInvalidFileNameChars())
                fileName = fileName.Replace(c, '_');

            return fileName;
        }
    }
}

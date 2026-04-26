using Azure.Storage.Blobs;
using CS.Utilities.EmailTemplates.Interfaces;
using CS.Utilities.EmailTemplates.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace CS.Utilities.EmailTemplates.Storage
{
    public class AzureBlobEmailTemplateStore : IEmailTemplateStore
    {
        private readonly BlobContainerClient _containerClient;

        public AzureBlobEmailTemplateStore(string connectionString, string containerName)
        {
            _containerClient = new BlobContainerClient(connectionString, containerName);
            //_containerClient.CreateIfNotExists();
        }
        public async Task<string?> GetTemplateContentAsync(string templateName, string culture)
        {
            string blobName = $"{templateName}.{culture}.cshtml";

            BlobClient blobClient = _containerClient.GetBlobClient(blobName);

            if (!await blobClient.ExistsAsync())
            {
                return null;
            }

            var downloadResult = await blobClient.DownloadContentAsync();
            return downloadResult.Value.Content.ToString();
        }
        public async Task<EmailTemplate?> GetAsync(string name, string lang)
        {
            var blob = _containerClient.GetBlobClient($"{name}.{lang}.json");
            if (!await blob.ExistsAsync()) return null;
            var content = await blob.DownloadContentAsync();
            return JsonSerializer.Deserialize<EmailTemplate>(content.Value.Content.ToString());
        }

        public async Task SaveAsync(EmailTemplate template)
        {
            var blob = _containerClient.GetBlobClient($"{template.Name}.{template.LanguageCode}.json");
            var json = JsonSerializer.Serialize(template);
            using var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(json));
            await blob.UploadAsync(stream, overwrite: true);
        }

        public async Task<IEnumerable<EmailTemplate>> ListAsync()
        {
            var templates = new List<EmailTemplate>();
            await foreach (var blob in _containerClient.GetBlobsAsync())
            {
                var blobClient = _containerClient.GetBlobClient(blob.Name);
                var content = await blobClient.DownloadContentAsync();
                var template = JsonSerializer.Deserialize<EmailTemplate>(content.Value.Content.ToString());
                if (template != null) templates.Add(template);
            }
            return templates;
        }
    }
}

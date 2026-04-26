/*using Azure.Storage.Blobs;
using Azure.Storage.Sas;*/
using CS.Base.Domain.AzureStorage;
using CS.Base.Exceptions;
using CS.Base.Helpers.Streams.Interfaces;
using CS.Base.Interfaces.SaaS;
using CS.Infra.AzureStorage.Services;
/*using CS.WebMVC.Shared.Services.Helpers;*/
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
/*using Newtonsoft.Json;*/
using Controller = Microsoft.AspNetCore.Mvc.Controller;

namespace CS.WebMVC.Shared.DocumentUpload
{
    public class CommonDocumentUploadService : ICommonDocumentUploadService
    {
        private readonly ITenantContext _tenantContext;
        /*private readonly IUserClaimsAccessor _claimsAccessor;*/
        private readonly ISeekableStreamFactory _streamFactory;
        private readonly BlobStorageService _blobStorageService;
        private readonly IConfiguration _config;
        private readonly ILogger<CommonDocumentUploadService> _logger;

        public CommonDocumentUploadService(
            ITenantContext tenantContext,
            /*IUserClaimsAccessor claimsAccessor,*/
            ISeekableStreamFactory streamFactory,
            BlobStorageService blobStorageService,
            IConfiguration config,
            ILogger<CommonDocumentUploadService> logger)
        {
            _tenantContext = tenantContext;
            /*_claimsAccessor = claimsAccessor;*/
            _streamFactory = streamFactory;
            _blobStorageService = blobStorageService;
            _config = config;
            _logger = logger;
        }

        public async Task<IActionResult> AttachDocumentAsync(List<IFormFile> files, string entityId, string entityType, Controller controller)
        {
            try
            {
                var saasTenantId = _tenantContext.GetTenantId();

                /*var userInfo = _claimsAccessor.GetUserInfo(controller.User);*/

                if (files == null || !files.Any())
                    return controller.BadRequest(new { error = "No files uploaded." });

                string controllerName = controller.ControllerContext.RouteData.Values["controller"]?.ToString();
                var path = $"{saasTenantId}/{controllerName}/{entityId}/documents";

                List<string> fileNames = new();

                foreach (var file in files)
                {
                    if (file == null || file.Length == 0)
                        continue;

                    string fileName = file.FileName;
                    fileNames.Add(fileName);

                    using var input = file.OpenReadStream();
                    var safeStream = _streamFactory.EnsureSeekable(input);
                    safeStream.Seek(0, SeekOrigin.Begin);
                    await _blobStorageService.UploadFileAsync(path, fileName, safeStream);

                    // ❗ Optional: call your entity-specific service to persist metadata
                    // e.g., AttachDocumentToClaim, AttachDocumentToFinance, etc.
                    // This part should ideally be abstracted further using a strategy per entity type
                }

                return controller.Ok(new { success = true });
            }
            catch (StorageException ex)
            {
                _logger.LogError(ex, $"Upload failed with error: {ex.Message}");
                return controller.BadRequest(ex.Message);
            }
        }

        public async Task<string> GenerateUploadSas(string fileName, string entityId, string entityType, Controller controller)
        {
            var saasTenantId = _tenantContext.GetTenantId();

            string controllerName = controller.ControllerContext.RouteData.Values["controller"]?.ToString();
            var path = $"{saasTenantId}/{controllerName}/{entityId}/documents";

            TimeSpan ttl = TimeSpan.FromMinutes(5);
            UploadSasResult uploadSasResult = 
                await _blobStorageService.GenerateUploadSasAsync(path: path, fileName: fileName, expiresIn: ttl);

            return uploadSasResult.UploadUrl;
        }

        public async Task<IActionResult> AttachDocumentAsync(string saasTenantId, List<IFormFile> files, string entityId, string entityType, Controller controller)
        {
            try
            {
                //var saasTenantId = _tenantContext.GetTenantId();

                /*var userInfo = _claimsAccessor.GetUserInfo(controller.User);*/

                if (files == null || !files.Any())
                    return controller.BadRequest(new { error = "No files uploaded." });

                string controllerName = controller.ControllerContext.RouteData.Values["controller"]?.ToString();
                var path = $"{saasTenantId}/{controllerName}/{entityId}/documents";

                List<string> fileNames = new();

                foreach (var file in files)
                {
                    if (file == null || file.Length == 0)
                        continue;

                    string fileName = file.FileName;
                    fileNames.Add(fileName);

                    using var input = file.OpenReadStream();
                    var safeStream = _streamFactory.EnsureSeekable(input);
                    safeStream.Seek(0, SeekOrigin.Begin);
                    await _blobStorageService.UploadFileAsync(path, fileName, safeStream);

                    // ❗ Optional: call your entity-specific service to persist metadata
                    // e.g., AttachDocumentToClaim, AttachDocumentToFinance, etc.
                    // This part should ideally be abstracted further using a strategy per entity type
                }

                return controller.Ok(new { success = true });
            }
            catch (StorageException ex)
            {
                _logger.LogError(ex, $"Upload failed with error: {ex.Message}");
                return controller.BadRequest(ex.Message);
            }
        }

        public async Task<string> GenerateUploadSas(string saasTenantId, string fileName, string entityId, string entityType, Controller controller)
        {
            //var saasTenantId = _tenantContext.GetTenantId();

            string controllerName = controller.ControllerContext.RouteData.Values["controller"]?.ToString();
            var path = $"{saasTenantId}/{controllerName}/{entityId}/documents";

            TimeSpan ttl = TimeSpan.FromMinutes(5);
            UploadSasResult uploadSasResult =
                await _blobStorageService.GenerateUploadSasAsync(path: path, fileName: fileName, expiresIn: ttl);

            return uploadSasResult.UploadUrl;
        }
    }
}

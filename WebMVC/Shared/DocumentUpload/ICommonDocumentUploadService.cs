using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace CS.WebMVC.Shared.DocumentUpload
{
    public interface ICommonDocumentUploadService
    {
        Task<IActionResult> AttachDocumentAsync(List<IFormFile> files, string entityId, string entityType, Controller controller);
        Task<string> GenerateUploadSas(string fileName, string entityId, string entityType, Controller controller);
        Task<IActionResult> AttachDocumentAsync(string tenantId, List<IFormFile> files, string entityId, string entityType, Controller controller);
        Task<string> GenerateUploadSas(string tenantId, string fileName, string entityId, string entityType, Controller controller);
    }
}

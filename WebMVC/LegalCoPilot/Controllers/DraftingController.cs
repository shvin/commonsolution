using CS.Base.Utilities;
using CS.Infra.AzureStorage.Services;
using CS.Base.Domain.OpenXML;
using CS.Base.Domain.OpenXML.Dto;
using CS.Base.Helpers.OpenXML;
using CS.Infra.OpenXML;
/*using CS.WebMVC.Shared.Services.Helpers;
*//*using CS.WebMVC.Shared.UI.Services.DocumentUpload;
*/using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using Microsoft.AspNetCore.Components.Forms;
using CS.Base.Domain.OpenXML.ViewModel;
/*using Humanizer;
*/using System.Text;
using System.Text.Json;
using CS.Infra.OpenAI.Interfaces;
using CS.Base.Domain.Llm;
using CS.Base.Interfaces.Llm;
using CS.Base.Domain.Case;
using DiffPlex;
using DiffPlex.DiffBuilder;
using DiffPlex.DiffBuilder.Model;
using CS.Base.Domain.MicrosoftDocument.Word;
using LegalCoPilot.Models;
using LegalCoPilot.Helpers;
using CS.Base.Interfaces.MicrosoftDocument;
using CS.Base.Enums;
using System.Net;
using CS.Base.Interfaces.SaaS;
using CS.Base.Interfaces.UserIdentity;
using CS.WebMVC.Shared.DocumentUpload;
using CS.WebMVC.Shared.WebFoundation.Controllers;

namespace LegalCoPilot.Controllers
{
    [Route("Drafting")]
    [Authorize]
    public class DraftingController : AppControllerBase
    {
        private readonly ILogger<DraftingController> _logger;
        private readonly ITenantContext _tenantContext;
        private readonly ICommonDocumentUploadService _commonDocumentUploadService;
        private readonly BlobStorageService _blobStorage;
        private readonly IOpenAILegalCaseClient _openAILegalCaseClient;
        private readonly IAIExecutionContextAccessor _aiContext;
        private readonly IDocumentService _documentService;
		public DraftingController(ILogger<DraftingController> logger, IIdentityNormalizer identityNormalizer, ITenantContext tenantContext, ICommonDocumentUploadService commonDocumentUploadService, BlobStorageService blobStorage, IOpenAILegalCaseClient openAILegalCaseClient, IAIExecutionContextAccessor aiContext, IDocumentService documentService)
            : base(identityNormalizer)
        {
            _logger = logger;
            _tenantContext = tenantContext;
            _commonDocumentUploadService = commonDocumentUploadService;
            _blobStorage = blobStorage;
            _openAILegalCaseClient = openAILegalCaseClient;
            _aiContext = aiContext;
            _documentService = documentService;

		}

        public IActionResult Index()
        {
            var draftPublicId = PublicIdGenerator.GenerateWithTimestamp("DRF");

            ViewBag.DraftPublicId = draftPublicId;
            return View();
            //return View("demo");
        }

        [HttpGet("New")]
        public async Task<IActionResult> New()
        {
            //var saasTenantId = _tenantContext.GetTenantId();
            var saasTenantId = CurrentIdentity.InternalTenantId;

            var draftPublicId = PublicIdGenerator.GenerateWithTimestamp("DRF");

            ViewBag.DraftPublicId = draftPublicId;

            //return RedirectToAction(nameof(Index), new { draftPublicId });
            return View();
        }

        [HttpGet("{draftPublicId}", Name = "Index")]
        public async Task<IActionResult> Index(string draftPublicId)
        {
            //var saasTenantId = _tenantContext.GetTenantId();
            var saasTenantId = CurrentIdentity.InternalTenantId;

            ViewBag.DraftPublicId = draftPublicId;

            return View(viewName: "Index");
        }

		/* Invocation: Ajax from Index.cshtml */
		[HttpGet("CreateUploadSas")]
        public async Task<IActionResult> CreateUploadSas(string fileName, string draftPublicId)
        {
            string saasTenantId = CurrentIdentity.InternalTenantId;

            string uploadUri = await _commonDocumentUploadService.GenerateUploadSas(saasTenantId, fileName, draftPublicId, "LegalDrafts", this);

            return Ok(uploadUri);
        }

        [HttpPost("ParsePreview")]
        public IActionResult ParsePreview(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return BadRequest("No file uploaded.");

            // 1. Use the stream directly from the request
            using (var stream = file.OpenReadStream())
            {
                var parser = new OpenXmlDocumentParser();

                // Use the filename from the uploaded file for context
                // 2. Get the parsed Document Model
                DocumentModel parsedDoc = parser.ParseDocumentStream(stream, file.FileName);

                // 3. Build the Tree
                List<DocumentTreeNodeVm> treeNodes = DocumentTree.Build(parsedDoc);

                var options = new JsonSerializerOptions
                {
                    PropertyNamingPolicy = null // Preserves C# casing
                };

                // 4. Return the result directly to the UI
                return Ok(treeNodes);
            }
        }

        /* Invocation: Ajax from Index.cshtml, AFTER CreateUploadSas */
        [HttpGet("{draftPublicId}/{fileName}/ExtractClauses")]
		public async Task<IActionResult> ExtractClauses(string draftPublicId, string fileName)
		{
            //var saasTenantId = _tenantContext.GetTenantId();
            var saasTenantId = CurrentIdentity.InternalTenantId;

            string controllerName = this.ControllerContext.RouteData.Values["controller"]?.ToString();
			var path = $"{saasTenantId}/{controllerName}/{draftPublicId}/documents";

			Stream fileStream = await _blobStorage.DownloadFileAsync(path, fileName);

			var parser = new OpenXmlDocumentParser();

			// 1. Get the parsed Document Model
			DocumentModel parsedDoc = parser.ParseDocumentStream(fileStream, $"{path}/{fileName}");

			// 2. Build the Tree
			List<DocumentTreeNodeVm> treeNodes = DocumentTree.Build(parsedDoc);

			// 3. Serialize and save to Azure
			string treeNodesJson = JsonSerializer.Serialize(treeNodes);
			using var treeNodesJsonMs = new MemoryStream(Encoding.UTF8.GetBytes(treeNodesJson));
			await _blobStorage.UploadFileAsync(path, $"{draftPublicId}.clauses.json", treeNodesJsonMs);

			return RedirectToRoute("EditClauses", new
			{
				draftPublicId = draftPublicId,
				fileName = fileName
			});
		}

		/* Invocation: Redirected from  {draftPublicId}/{fileName}/ExtractClauses */
		[HttpGet("{draftPublicId}/{fileName}/EditClauses", Name = "EditClauses")]
        public async Task<IActionResult> EditClausesAsync(string draftPublicId, string fileName)
        {
            //var saasTenantId = _tenantContext.GetTenantId();
            var saasTenantId = CurrentIdentity.InternalTenantId;

            string controllerName = this.ControllerContext.RouteData.Values["controller"]?.ToString();
            var path = $"{saasTenantId}/{controllerName}/{draftPublicId}/documents";

            string clauseJsonFileName = /*Path.GetFileNameWithoutExtension(fileName)*/ draftPublicId + ".clauses.json";

            var stream = await _blobStorage.DownloadFileAsync(path, clauseJsonFileName);

            using var reader = new StreamReader(stream);
            string json = await reader.ReadToEndAsync();

            ViewBag.DraftPublicId = draftPublicId;
			ViewBag.FileName = fileName;

			// OLD 'flattened' clauses
			//var clauses = JsonSerializer.Deserialize<List<ClauseJson>>(json);

			// NEW clause tree
			var clauses = JsonSerializer.Deserialize<List<DocumentTreeNodeVm>>(json);

            /*if (clause == null)
                return NotFound();*/

            return View(clauses);
        }

        [HttpGet("{draftPublicId}/ReviewClauses/{nodeId}/{actionType}/EditClause")]
        public async Task<IActionResult> RedraftClauseAsync(string draftPublicId, string nodeId, ClauseEditType actionType)
        {
            //var saasTenantId = _tenantContext.GetTenantId();
            var saasTenantId = CurrentIdentity.InternalTenantId;

            string controllerName = this.ControllerContext.RouteData.Values["controller"]?.ToString();
            var path = $"{saasTenantId}/{controllerName}/{draftPublicId}/documents";

            string clauseJsonFileName = /*Path.GetFileNameWithoutExtension(fileName)*/ draftPublicId + ".clauses.json";

            var stream = await _blobStorage.DownloadFileAsync(path, clauseJsonFileName);

            using var reader = new StreamReader(stream);
            string json = await reader.ReadToEndAsync();

            // OLD 'flattened' clauses
            //var clauses = JsonSerializer.Deserialize<List<ClauseJson>>(json);

            // NEW clause tree
            var clauses = JsonSerializer.Deserialize<List<DocumentTreeNodeVm>>(json);

            // OLD 'flattened' clauses
            //var clause = clauses.FirstOrDefault(x => x.nodeId == Guid.Parse(nodeId));

            // NEW clause tree
            var clause = FindNode(clauses, nodeId);

            if (clause == null)
                return NotFound();

            using var scope =
                new AIExecutionContextScope(
                    _aiContext,
                    new AIExecutionContext
                    {
                        TenantId = saasTenantId,
                        EntityPublicId = draftPublicId,
                        ExecutionId = Guid.NewGuid().ToString(),
                        CommandName = "GetClause",
                        CorrelationId = HttpContext.TraceIdentifier
                    });

            ClauseEditResultDTO clauseEditResultDTO =  
                await _openAILegalCaseClient.EditClauseAsync(clause.FullText, actionType);

            var diffBuilder = new SideBySideDiffBuilder(new Differ());

            var diffModel = diffBuilder.BuildDiffModel(clause.FullText, clauseEditResultDTO.EditedClause);

            var viewModel = new List<ClauseDiffViewModel>();

            viewModel.Add(new ClauseDiffViewModel
            {
                DiffModel = diffModel
            });

            //return View(viewName: "ClauseDiff", model: viewModel);

            // Project the diff into a clean JSON structure
            var result = new
            {
                oldLines = diffModel.OldText.Lines.Select(l => new {
                    type = l.Type.ToString().ToLower(), // e.g., "modified", "inserted"
                    text = l.Text,
                    subPieces = l.SubPieces.Select(s => new {
                        type = s.Type.ToString().ToLower(),
                        text = s.Text
                    })
                }),
                newLines = diffModel.NewText.Lines.Select(l => new {
                    type = l.Type.ToString().ToLower(),
                    text = l.Text,
                    subPieces = l.SubPieces.Select(s => new {
                        type = s.Type.ToString().ToLower(),
                        text = s.Text
                    })
                })
            };

            //return Json(result);

            return Json(new
            {
                diffModel = diffModel,
                redraftedClause = clauseEditResultDTO.EditedClause,
                draftingNotes = clauseEditResultDTO.ChangesSummary,
                confidenceLevel = clauseEditResultDTO.ConfidenceLevel
            });
        }

		/* Invocation: Save Changed in EditClauses.cshtml */
		[HttpPost("{draftPublicId}/ReviewClauses/{nodeId}/UpdateClause")]
		// [ValidateAntiForgeryToken] // Recommended for security in MVC (requires sending the token in JS headers)
		public async Task<IActionResult> UpdateClause(string draftPublicId, [FromBody] ClauseUpdateRequest request)
		{
			if (request == null || string.IsNullOrEmpty(request.NodeId))
			{
				return BadRequest(new { success = false, message = "Invalid data provided." });
			}

			try
			{
                // TODO: Update your database or in-memory model here
                // var success = await _documentService.UpdateClauseTextAsync(request.NodeId, request.EditedText);

                //var saasTenantId = _tenantContext.GetTenantId();
                var saasTenantId = CurrentIdentity.InternalTenantId;

                string controllerName = this.ControllerContext.RouteData.Values["controller"]?.ToString();
				var path = $"{saasTenantId}/{controllerName}/{draftPublicId}/documents";

				string clauseJsonFileName = /*Path.GetFileNameWithoutExtension(fileName)*/ draftPublicId + ".clauses.json";

				var stream = await _blobStorage.DownloadFileAsync(path, clauseJsonFileName);

				using var reader = new StreamReader(stream);
				string json = await reader.ReadToEndAsync();

				var clauses = JsonSerializer.Deserialize<List<DocumentTreeNodeVm>>(json);

				var clause = FindNode(clauses, request.NodeId);

				if (clause == null)
					return NotFound(new { success = false, message = "Document section not found." });

				// 1. Update the properties of the found node
				clause.FullText = request.EditedText;
				clause.DisplayText = request.EditedText.Length > 50 ? request.EditedText.Substring(0, 50) + "..." : request.EditedText;

				/* Since clauses contains a nested hierarchy of objects, 
				 * FindNode drills down and finds the memory address of that specific node. 
				 * When you execute clause.FullText = request.EditedText;, 
				 * the data is changed right inside the clauses list. 
				 * When you call JsonSerializer.Serialize(clauses), 
				 * it traverses the whole tree and picks up your newly updated text automatically. 
                 */

				// 2. Serialize the updated tree back to JSON
				// It's good practice to keep the formatting clean, though not strictly required
				var jsonOptions = new JsonSerializerOptions { WriteIndented = true };
				string updatedJson = JsonSerializer.Serialize(clauses, jsonOptions);

				// 3. Convert the updated JSON string into a Stream
				using var uploadStream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(updatedJson));

				// 4. Upload/Overwrite the file back to Azure Blob Storage
				// Note: Replace 'UploadFileAsync' with the actual method name your _blobStorage service uses
				await _blobStorage.UploadFileAsync(path, clauseJsonFileName, uploadStream);

				return Json(new { success = true, message = "Document section successfully updated." });
			}
			catch (System.Exception ex)
			{
				// Log exception
				return StatusCode(500, new { success = false, message = ex.Message });
			}
		}

		[HttpGet("{draftPublicId}/{fileName}/ExportTrackedDocx")]
		public async Task<IActionResult> ExportTrackedDocx(string draftPublicId, string fileName)
		{
            //var saasTenantId = _tenantContext.GetTenantId();
            var saasTenantId = CurrentIdentity.InternalTenantId;

            string controllerName = this.ControllerContext.RouteData.Values["controller"]?.ToString();
			var path = $"{saasTenantId}/{controllerName}/{draftPublicId}/documents";

			string clauseJsonFileName = draftPublicId + ".clauses.json";

			// Convert "Srinivas &amp; Family" back to "Srinivas & Family"
			string decodedFileName = WebUtility.HtmlDecode(fileName);

			// 1. Download the UNTOUCHED, original .docx from Blob Storage
			var originalDocxStream = await _blobStorage.DownloadFileAsync(path, decodedFileName);

			// 2. Download the UPDATED JSON from Blob storage (which contains all the user's edits)
			var jsonStream = await _blobStorage.DownloadFileAsync(path, clauseJsonFileName);
			using var reader = new StreamReader(jsonStream);
			var clauses = JsonSerializer.Deserialize<List<DocumentTreeNodeVm>>(await reader.ReadToEndAsync());

			// 3. Generate the Tracked document using your existing engine
			// (Inject IDocumentProcessingService _docService in your controller constructor)
			byte[] trackedDocxBytes = _documentService.GenerateTrackedDocument(originalDocxStream, clauses, $"{CurrentIdentity.Email} (MyLEXPilot)");

			var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmm");

			var outputFileName = $"{decodedFileName}_{timestamp}.docx";

			// 4. Return the tracked file to the user
			return File(
				trackedDocxBytes,
				"application/vnd.openxmlformats-officedocument.wordprocessingml.document",
				$"{outputFileName}"
			);
		}
		private DocumentTreeNodeVm FindNode(List<DocumentTreeNodeVm> nodes, string targetNodeId)
        {
            if (nodes == null) return null;

            foreach (var node in nodes)
            {
                // Did we find it?
                if (node.NodeId == targetNodeId)
                    return node;

                // If not, search inside its children!
                var foundInChildren = FindNode(node.Children, targetNodeId);

                if (foundInChildren != null)
                    return foundInChildren;
            }

            return null; // Not found in this branch
        }

        /* OLD Code down here */
		static List<DocumentNode> Flatten(List<DocumentNode> nodes)
		{
			var result = new List<DocumentNode>();

			foreach (var node in nodes)
			{
				result.Add(node);

				if (node.Children != null && node.Children.Count > 0)
					result.AddRange(Flatten(node.Children));
			}

			return result;
		}
		[HttpGet("{draftPublicId}/ReviewClauses/{nodeId}")]
		public async Task<IActionResult> GetClauseAsync(string draftPublicId, string nodeId)
		{
            //var saasTenantId = _tenantContext.GetTenantId();
            var saasTenantId = CurrentIdentity.InternalTenantId;

            string controllerName = this.ControllerContext.RouteData.Values["controller"]?.ToString();
			var path = $"{saasTenantId}/{controllerName}/{draftPublicId}/documents";

			string clauseJsonFileName = /*Path.GetFileNameWithoutExtension(fileName)*/ draftPublicId + ".clauses.json";

			var stream = await _blobStorage.DownloadFileAsync(path, clauseJsonFileName);

			using var reader = new StreamReader(stream);
			string json = await reader.ReadToEndAsync();

			// OLD 'flattened' clauses
			//var clauses = JsonSerializer.Deserialize<List<ClauseJson>>(json);

			// NEW clause tree
			var clauses = JsonSerializer.Deserialize<List<DocumentTreeNodeVm>>(json);

			using var scope =
				new AIExecutionContextScope(
					_aiContext,
					new AIExecutionContext
					{
						TenantId = saasTenantId,
						EntityPublicId = draftPublicId,
						ExecutionId = Guid.NewGuid().ToString(),
						CommandName = "GetClause",
						CorrelationId = HttpContext.TraceIdentifier
					});

			//await _openAILegalCaseClient.RedraftClauseAsync("The Player shall exclusively participate in all official matches.");

			// OLD 'flattened' clauses
			//var clause = clauses.FirstOrDefault(x => x.nodeId == Guid.Parse(nodeId));

			// NEW clause tree
			var clause = FindNode(clauses, nodeId);

			if (clause == null)
				return NotFound();

			return Json(new
			{
				heading = clause.DisplayText,
				bodyText = clause.FullText
			});


			return null;
		}
	}
	public class AIExecutionContextScope : IDisposable
    {
        private readonly IAIExecutionContextAccessor _accessor;

        public AIExecutionContextScope(
            IAIExecutionContextAccessor accessor,
            AIExecutionContext context)
        {
            _accessor = accessor;
            _accessor.Current = context;
        }

        public void Dispose()
        {
            _accessor.Current = null;
        }
    }
    public class ClauseJson
    {
        public int index { get; set; }
        public Guid nodeId { get; set; }
        public string heading { get; set; }
        public string snippet { get; set; }
        public string body { get; set; }
    }
    public class NodeJson
    {
        public string NodeId { get; set; }
        public int ParagraphIndex { get; set; }
        public string Type { get; set; } // "Heading", "List", "Para"
        public string Prefix { get; set; }
        public string DisplayText { get; set; }
        public string FullText { get; set; }

        public string nodeId { get; set; }
        public string heading { get; set; }
        public string snippet { get; set; }
        public string body { get; set; }
    }
}

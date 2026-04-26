using ClaimsCoPilot.Helpers;
using ClaimsCoPilot.Models;
using CS.Base.Domain.Claim;
using CS.Base.Domain.Http;
using CS.Base.Entities.Workflow;
using CS.Base.Interfaces.Storage;
using CS.Infra.AzureStorage.Exceptions;
using CS.Infra.AzureStorage.Services;
using CS.Infra.OpenAI.Exceptions;
using CS.Infrastructure.Http.Interfaces;
using CS.Services.Analytics.Interfaces;
using CS.Services.Analytics.Services;
using CS.Services.ClaimsGenie.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Graph.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Diagnostics;
using System.Text;
using System.Text.Json;
using JsonSerializer = System.Text.Json.JsonSerializer;

namespace ClaimsCoPilot.Controllers
{
    [Route("{tenantId}/claims")]
    public class ClaimsController : Controller
    {
        private readonly ILogger<ClaimsController> _logger;
        private readonly IClaimService _claimService;
        private readonly IStorageService _blobStorageService;
        private readonly IWebHostEnvironment _env;
        protected readonly ICSHttpClient _csHttpClient;
        private readonly IKpiService _KpiService;
        private readonly IConfiguration _config;
        private readonly Boolean _DevTesting;
        private const string GEMINI_API_URL = "https://generativelanguage.googleapis.com/v1beta/models/gemini-2.5-flash:generateContent";
        public ClaimsController(IConfiguration config, IKpiService KpiService, ICSHttpClient csHttpClient, IWebHostEnvironment env, IClaimService claimService, ILogger<ClaimsController> logger, IStorageService blobStorageService)
        {
            _claimService = claimService;
            _KpiService = KpiService;
            _logger = logger;
            _config = config;
            _blobStorageService = blobStorageService;
            _env = env;
            _csHttpClient = csHttpClient;

            _DevTesting = _config.GetValue<bool>("DevTesting"); ;
        }

        [HttpGet("AIStudio")]
        public async Task<IActionResult> AIStudio()
        {
            var saasTenantId = "";
            var userEmail = "anamica@nomail.com";

            return View();
        }

        [HttpGet("InvoiceGuardUpload")]
        public async Task<IActionResult> InvoiceGuardUpload()
        {
            var saasTenantId = "";
            var userEmail = "anamica@nomail.com";

            return View();
        }

        [HttpGet("ClaimDetail")]
        public async Task<IActionResult> ClaimDetail()
        {
            var saasTenantId = "";
            var userEmail = "anamica@nomail.com";

            return View();
        }

        [HttpGet("InvoiceAnalyzer")]
        public async Task<IActionResult> InvoiceAnalyzer()
        {
            var saasTenantId = "";
            var userEmail = "anamica@nomail.com";

            return View();
        }

        [HttpGet("FNOLAnalysis")]
        public async Task<IActionResult> FNOLAnalysis()
        {
            var saasTenantId = "";
            var userEmail = "anamica@nomail.com";

            return View();
        }

        [HttpPost("Analyze")]
        public async Task<IActionResult> Analyze(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return BadRequest(new { error = "No file uploaded." });

            try
            {
                // 1. Convert Image to Base64
                string base64Image;
                using (var ms = new MemoryStream())
                {
                    await file.CopyToAsync(ms);
                    base64Image = Convert.ToBase64String(ms.ToArray());
                }

                // 2. Prepare the Prompt
                var promptText = @"
                    You are an expert forensic accountant. Analyze this invoice image for authenticity.
                    Tasks:
                    1. Extract vendor details (Name, Address, Phone).
                    2. Check if the business appears legitimate.
                    3. Look for digital alterations, font inconsistencies, layout irregularities, and mathematical errors.

                    Return a RAW JSON object (no markdown, no code fences) matching this structure:
                    {
                        ""isAuthentic"": boolean,
                        ""confidenceScore"": number (0-100),
                        ""riskLevel"": ""LOW"" | ""MEDIUM"" | ""HIGH"",
                        ""summary"": ""A brief 1-2 sentence summary."",
                        ""detailedReasoning"": [""List of specific reasons""],
                        ""redFlags"": [""List of anomalies""],
                        ""extractedMerchant"": ""Merchant Name"",
                        ""extractedMerchantAddress"": ""Address or null"",
                        ""extractedDate"": ""Date"",
                        ""extractedTotal"": ""Total Amount"",
                        ""vendorVerification"": {
                            ""isVerified"": boolean,
                            ""notes"": ""Details on findings"",
                            ""groundingUrls"": []
                        }
                    }";

                // 3. Construct Gemini Request Payload
                var requestBody = new
                {
                    contents = new[]
                    {
                        new
                        {
                            parts = new object[]
                            {
                                new { text = promptText },
                                new
                                {
                                    inline_data = new
                                    {
                                        mime_type = file.ContentType,
                                        data = base64Image
                                    }
                                }
                            }
                        }
                    }
                };

                // 4. Send Request to Google
                var apiKey = _config["GeminiSettings:ApiKey"];
                var url = $"{GEMINI_API_URL}?key={apiKey}";

                var request = new CSHttpRequest
                {
                    Url = $"{GEMINI_API_URL}?key={apiKey}",
                    AuthZType = CSHttpRequestAuthZType.None,
                    Token = "",
                    Payload = JsonConvert.SerializeObject(requestBody)
                };

                var response = await _csHttpClient.PostJsonAsync(request);

                // 5. Parse Response
                var resultJson = response.Body;

                // Extract the actual text from Gemini's complex response structure
                using var doc = JsonDocument.Parse(resultJson);
                var candidates = doc.RootElement.GetProperty("candidates");
                var contentText = candidates[0]
                                    .GetProperty("content")
                                    .GetProperty("parts")[0]
                                    .GetProperty("text")
                                    .GetString();

                // 6. Clean Markdown (Gemini often wraps JSON in ```json ... ```)
                var cleanJson = CleanJsonString(contentText);

                // 7. Deserialize to our specific model to ensure validity
                var analysisResult = JsonSerializer.Deserialize<InvoiceAnalysisResult>(cleanJson, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                return Ok(analysisResult);
            }
            catch (Exception ex)
            {
                // Log the exception in a real app
                return StatusCode(500, new { error = "Internal Server Error", details = ex.Message });
            }
        }

        // Helper to remove Markdown code blocks if Gemini returns them
        private string CleanJsonString(string json)
        {
            if (string.IsNullOrEmpty(json)) return json;
            json = json.Replace("```json", "").Replace("```", "").Trim();
            return json;
        }

        // GET /{tenantId}/claim?type=fnol
        public async Task<IActionResult> Index(string tenantId, string type)
        {
            var saasTenantId = tenantId;
            var userEmail = "anamica@nomail.com";

            // ✅ Validate tenant
            /*if (!await _tenantValidator.IsValidTenantAsync(tenantId, User))
                return NotFound("Invalid tenant");*/

            // ✅ Validate type
            if (!TryParseClaimType(type, out var claimType))
                return BadRequest($"Unsupported claim type: {type}");

            var claims = await _claimService.GetAllClaimFnolsAsync(saasTenantId);

            // Initialize chat assistant config
            var vm = new ClaimViewModel
            {
                Tenant = tenantId,
                ClaimType = claimType,
                Title = "🧠 Claims Assistant",
                ShowFnolUpload = true,
                ShowAIQuestions = true,
                claimsList = claims.ToList()
            };            

            return View(vm);
        }
        
        [HttpPost]
        public async Task<IActionResult> Create(string tenantId, string type, List<IFormFile> files)
        {
            try
            {
                var saasTenantId = tenantId;
                var userEmail = "anamica@nomail.com";

                if (files == null || files.Count == 0)
                    return BadRequest(new { error = "No file uploaded" });

                string claimPublicId =
                    await _claimService.CreateClaimFnolWithDocumentAsync(
                        saasTenantId, userEmail, files[0].FileName);

                string controllerName = ControllerContext.RouteData.Values["controller"]?.ToString();

                var path = $"{saasTenantId}/{controllerName}/{claimPublicId}/documents";
                var fileName = files[0].FileName;

                using var stream = files[0].OpenReadStream();
                await _blobStorageService.UploadFileAsync(path, fileName, stream);

                WorkflowDefinition wfDef = new WorkflowDefinition
                {
                    SaaSTenantId = saasTenantId,
                    TrigerredBy = userEmail,
                    TargetEntityType = "Claim",
                    ReferenceId = Guid.NewGuid().ToString(),
                    TargetEntityId = claimPublicId,
                    Name = "CreateClaimFromFNOLDocument",
                    Description = "CreateClaimFromFNOLDocument",
                    Steps = new List<WorkflowDefinitionStep>
                    {
                        new WorkflowDefinitionStep
                        {
                            Name = "ExtractDocumentText",
                            Command = "ExtractDocumentText",
                            Description = "ExtractDocumentText",
                            Inputs = new Dictionary<string, string>
                            {
                                { "BlobPath", $"{path}" },
                                { "FileName", $"{fileName}" },
                                { "Provider", "azure" }
                            }
                        },
                        new WorkflowDefinitionStep
                        {
                            Name = "CreateClaimFromDocument",
                            Command = "CreateClaimFromDocument",
                            Description = "CreateClaimFromDocument",
                        },
                        new WorkflowDefinitionStep
                        {
                            Name = "IndexDocument",
                            Command = "IndexDocument",
                            Description = "IndexDocument",
                        }
                    }
                };

                CSHttpResponse response;

                var request = new CSHttpRequest
                    {
                        Url = $"https://claimscopilotapi.azurewebsites.net/fnol-agent",
                        AuthZType = CSHttpRequestAuthZType.None,
                        Token = "",
                        Payload = JsonConvert.SerializeObject(wfDef)
                    };

                try
                {
                    response = await _csHttpClient.PostJsonAsync(request);
                }
                catch (Exception ex)
                {
                    // 🔥 Wrap unexpected exceptions (e.g., serialization, network issues)
                    throw new OpenAIClientException("Request to OpenAI failed", ex);
                }

                if (!response.IsSuccessfull)
                {
                    // 🔥 Controlled failure from CSHttpClient
                    throw new OpenAIClientException($"OpenAI API error: {response.ErrorDescription}");
                }

                var workflow = JsonConvert.DeserializeObject<WorkflowContext>(response.Body);

                bool allSuccess = workflow?.Results != null && workflow.Results.All(r => r.Success);
                bool lastErrorIsNull = workflow?.LastError == null;

                bool workflowStatus = allSuccess && lastErrorIsNull;

                return Ok(new { success = workflowStatus });
            }
            catch (StorageException ex)
            {
                _logger.LogError(ex, $"Upload failed with error: {ex.Message}");
                TempData["Error"] = "Upload failed: " + ex.Message;
                return BadRequest(ex.Message);
            }
        }

        [HttpGet("All")]
        public async Task<IActionResult> GetClaimsAsync(string tenantId, string type)
        {
            var saasTenantId = tenantId;
            var userEmail = "anamica@nomail.com";

            var claims = await _claimService.GetAllClaimFnolsAsync(saasTenantId);

            return Ok(claims.ToList());
        }
        
        [HttpGet("{claimPublicId}")]
        public async Task<IActionResult> GetFnolDetailsAsync(string tenantId, string type, string claimPublicId)
        {
            var saasTenantId = tenantId;
            var userEmail = "anamica@nomail.com";

            if(!TryParseClaimType(type, out var claimType))
                return BadRequest($"Unsupported claim type: {type}");

            ClaimViewModel cvm = new ClaimViewModel
            {
                Tenant = tenantId,
                ClaimType = claimType,
                Title = "🧠 Claims Assistant",
                ShowFnolUpload = false,
                ShowAIQuestions = false
            };

            switch (claimType)
            {
                case ClaimType.Fnol:
                    cvm.ShowFnolUpload = false;
                    cvm.ShowAIQuestions = true;
                    break;

                case ClaimType.Estimate:
                    break;
                
                default:
                    break;
            }

            // Initialize chat assistant config
            ViewBag.ClaimViewModel = cvm;

            var claimDetail = await _claimService.GetClaimFnolSummaryAsync(saasTenantId, claimPublicId);
            var claimAttachments = await _claimService.GetClaimFnolDocumentsAsync(saasTenantId, claimPublicId);

            ViewBag.ClaimPublicId = claimPublicId;
            ViewBag.ClaimDetail = claimDetail;
            ViewBag.ClaimAttachments = claimAttachments;

            return View("ClaimWorkspace");
        }

        [HttpPost("{claimPublicId}/AttachDocument")]
        public async Task<IActionResult> AttachDocumentAsync(string tenantId, List<IFormFile> files, string claimPublicId)
        {
            try
            {
                //string saasTenantId = HttpContext.Session.GetString("SaaSTenantId");
                var saasTenantId = tenantId;
                var userEmail = "anamica@nomail.com";

                if (files == null || !files.Any())
                    return BadRequest(new { error = "No files uploaded." });

                string controllerName = ControllerContext.RouteData.Values["controller"]?.ToString();
                var path = $"{saasTenantId}/{controllerName}/{claimPublicId}/documents";

                List<string> fileNames = new();

                Console.WriteLine($"Total files: {files.Count}");

                CSHttpResponse response;

                foreach (var file in files)
                {
                    if (file == null || file.Length == 0)
                        continue;

                    string fileName = file.FileName;
                    fileNames.Add(fileName);

                    using var input = file.OpenReadStream();

                    var sw = Stopwatch.StartNew();


                    // ✅ Step 1: Ensure the stream is seekable
                    //var safeStream = _streamFactory.EnsureSeekable(input);
                    using var safeStream = file.OpenReadStream();
                    // ✅ Step 2: Analyze
                    //bool hasImage = await _pdfService.ContainsImageAsync(safeStream);

                    // ✅ Step 3: Rewind for reuse
                    //safeStream.Seek(0, SeekOrigin.Begin);

                    // ✅ Step 4: Upload to blob
                    await _blobStorageService.UploadFileAsync(path, fileName, safeStream);
                    Console.WriteLine($"[Total UploadFileAsync] Completed in {sw.ElapsedMilliseconds} ms");
                    //string json = await _pdfService.ExtractImagesAsync(path, fileName, _blobStorageService);

                    string documentPublicId =
                    await _claimService.AttachDocumentToClaimAsync(
                        saasTenantId, claimPublicId, userEmail, file.FileName);

                    WorkflowDefinition wfDef = new WorkflowDefinition
                    {
                        SaaSTenantId = saasTenantId,
                        TrigerredBy = userEmail,
                        TargetEntityType = "Claim",
                        ReferenceId = Guid.NewGuid().ToString(),
                        TargetEntityId = claimPublicId,
                        Name = "IndexDocument",
                        Description = "IndexDocument",
                        Steps = new List<WorkflowDefinitionStep>
                        {
                            new WorkflowDefinitionStep
                            {
                                Name = "ExtractDocumentText",
                                Command = "ExtractDocumentText",
                                Description = "ExtractDocumentText",
                                Inputs = new Dictionary<string, string>
                                {
                                    { "BlobPath", $"{path}" },
                                    { "FileName", $"{fileName}" },
                                    { "Provider", "azure" }
                                }
                            },
                            new WorkflowDefinitionStep
                            {
                                Name = "IndexDocument",
                                Command = "IndexDocument",
                                Description = "IndexDocument",
                            }
                        }
                    };

                    var request = new CSHttpRequest
                    {
                        Url = $"https://claimscopilotapi.azurewebsites.net/textextract-agent",
                        AuthZType = CSHttpRequestAuthZType.None,
                        Token = "",
                        Payload = JsonConvert.SerializeObject(wfDef)
                    };

                    try
                    {
                        response = await _csHttpClient.PostJsonAsync(request);
                    }
                    catch (Exception ex)
                    {
                        // 🔥 Wrap unexpected exceptions (e.g., serialization, network issues)
                        throw new OpenAIClientException("Request to OpenAI failed", ex);
                    }

                    if (!response.IsSuccessfull)
                    {
                        // 🔥 Controlled failure from CSHttpClient
                        throw new OpenAIClientException($"OpenAI API error: {response.ErrorDescription}");
                    }

                    var workflow = JsonConvert.DeserializeObject<WorkflowContext>(response.Body);

                    bool allSuccess = workflow?.Results != null && workflow.Results.All(r => r.Success);
                    bool lastErrorIsNull = workflow?.LastError == null;

                    bool workflowStatus = allSuccess && lastErrorIsNull;

                    return Ok(new { success = workflowStatus });

                }

                Console.WriteLine($"Files uploaded into: {path}");

                // ✅ Return redirect URL
                return Ok(new { success = true });
            }
            catch (StorageException ex)
            {
                _logger.LogError(ex, $"Upload failed with error: {ex.Message}");
                TempData["Error"] = "Upload failed: " + ex.Message;
                return BadRequest(ex.Message);
            }
        }

        [HttpGet("{claimPublicId}/Document")]
        public async Task<IActionResult> StreamPdf(string tenantId, string claimPublicId, string fileName)
        {
            var saasTenantId = tenantId;
            var userEmail = "anamica@nomail.com";

            string controllerName = ControllerContext.RouteData.Values["controller"]?.ToString();

            var path = $"{saasTenantId}/{controllerName}/{claimPublicId}/documents";

            var stream = await _blobStorageService.DownloadFileAsync(path, fileName);
            return File(stream, "application/pdf");
        }
        
        private bool TryParseClaimType(string type, out ClaimType claimType)
        {
            if (string.IsNullOrWhiteSpace(type))
            {
                claimType = default;
                return false;
            }

            return Enum.TryParse(type, ignoreCase: true, out claimType)
                   && Enum.IsDefined(typeof(ClaimType), claimType);
        }

        [HttpGet("{claimPublicId}/FetchMetrics")]
        public async Task<IActionResult> FetchMetricsAsync(string tenantId, string claimPublicId)
        {
            var saasTenantId = tenantId;
            var userEmail = "anamica@nomail.com";

            var metricSchema = MetricSchemaLoader.LoadSchemas("Prompts/ClaimScore.json");

            var step = new WorkflowDefinitionStep
            {
                Name = "CalculateClaimMetrics",
                Command = "CalculateClaimMetrics",
                Description = "CalculateClaimMetrics"
            };

            WorkflowDefinition wfDef = new WorkflowDefinition
            {
                SaaSTenantId = saasTenantId,
                TrigerredBy = userEmail,
                TargetEntityType = "Claim",
                ReferenceId = Guid.NewGuid().ToString(),
                TargetEntityId = claimPublicId,
                Name = "CalculateClaimMetrics",
                Description = "Calculate Claim Metrics",
                Steps = new List<WorkflowDefinitionStep> { step }
            };

            var wfDefWithMetrics = new
            {
                wfDef,                // original workflow def
                MetricSchemas = metricSchema // add loaded metric schemas
            };

            ClaimScoreRequest csReq = new ClaimScoreRequest();
            csReq.WfDef = wfDef;
            csReq.MetricSchemas = metricSchema;

            var reqPayload = JsonConvert.SerializeObject(csReq);

            var staticResponse = @"
{""LiabilityCheck"":{""Value"":""Shared Negligence"",""Notes"":""The claimant may have contributed to the incident by not avoiding the wet spot."",""Reasoning"":""[1] The insured owed a duty of care to maintain safe premises. [2] The claimant had a duty to avoid obvious hazards. [3] The insured breached their duty by not placing caution signs. [4] The claimant's actions suggest possible contributory negligence by stepping into the wet area intentionally."",""References"":[""4 WitnessInterview.pdf, Page 2""],""ConfidenceLabel"":""Medium"",""ConfidenceValue"":0.75},""PolicyCheck"":{""Value"":""Active"",""Notes"":""The policy is active and covers slip and fall incidents at the supermarket."",""Reasoning"":""[1] The policy is in force as of the date of loss. [2] The claimant is eligible as they were a customer at the insured location. [3] The policy covers liability for slip and fall incidents. [4] No exclusions or endorsements were noted that would affect this claim. [5] The claimed loss does not exceed policy limits. [6] Deductible applicability is not specified but typically applies to property damage, not liability claims. [7] The claim was reported within a reasonable timeframe, complying with policy conditions."",""References"":[""1 FNOL.pdf, Page 1""],""ConfidenceLabel"":""High"",""ConfidenceValue"":0.9},""NextSteps"":null,""SeverityOfLoss"":null,""LossPropensity"":{""Value"":""Medium"",""Notes"":""The expected settlement cost is between $5,001 and $10,000 based on medical expenses and typical settlements for similar injuries."",""Reasoning"":""[1] Similar past settlements for slip and fall cases typically fall within this range. [2] Medical expenses are moderate, and no surgery was required. [3] The jurisdiction does not have a high tendency for large settlements. [4] Attorney involvement suggests a more formal claim process, potentially increasing costs."",""References"":[""3 MedicalCenter.pdf, Page 1"",""5 SignedRepLetter.pdf, Page 1""],""ConfidenceLabel"":""Medium"",""ConfidenceValue"":0.7},""LitigationPropensity"":{""Value"":""Likely"",""Notes"":""The claimant is represented by an attorney, increasing the likelihood of litigation."",""Reasoning"":""[1] Attorney involvement is a strong indicator of potential litigation. [2] The claimant's behavior and witness statements suggest a contentious claim. [3] The jurisdiction has a moderate litigiousness score. [4] Liability defense is weakened by lack of caution signs. [5] Damages are not overly complex but involve multiple injuries."",""References"":[""5 SignedRepLetter.pdf, Page 1"",""4 WitnessInterview.pdf, Page 2""],""ConfidenceLabel"":""High"",""ConfidenceValue"":0.85},""SIUAlert"":{""Value"":true,""Notes"":""Potential fraud indicators are present based on witness statements and claimant behavior."",""Reasoning"":""[1] The claimant's behavior was inconsistent with typical injury responses. [2] Witnesses noted the fall seemed intentional. [3] No red flags from providers or attorneys, but claimant's actions raise suspicion. [4] No external enrichment indicators. [5] The claimant's behavior post-incident and statements suggest possible exaggeration or staging of the fall."",""References"":[""4 WitnessInterview.pdf, Page 2"",""4 WitnessInterview.pdf, Page 3""],""ConfidenceLabel"":""High"",""ConfidenceValue"":0.9},""ClaimComplexity"":null,""PolicyCoverageSummary"":null,""PolicyPeriodCheck"":null,""InsuredNameMatch"":null,""PolicyPremiumPaid"":null,""WitnessStatementSummary"":null,""AttorneyDemandSummary"":null,""WitnessAttorneyConsistency"":null,""ClaimedExpensesSummary"":null,""UncoveredExpenses"":null,""UnrelatedExpenses"":null,""ExpenseDiscrepancies"":null}";

            if (_DevTesting)
                return Content(staticResponse, "application/json");

            CSHttpResponse response;

            var request = new CSHttpRequest
            {
                Url = $"https://claimscopilotapi.azurewebsites.net/calculate-claim-metrics",
                AuthZType = CSHttpRequestAuthZType.None,
                Token = "",
                Payload = reqPayload
            };

            try
            {
                response = await _csHttpClient.PostJsonAsync(request);
            }
            catch (Exception ex)
            {
                // 🔥 Wrap unexpected exceptions (e.g., serialization, network issues)
                throw new OpenAIClientException("Request to OpenAI failed", ex);
            }

            if (!response.IsSuccessfull)
            {
                // 🔥 Controlled failure from CSHttpClient
                throw new OpenAIClientException($"OpenAI API error: {response.ErrorDescription}");
            }
            Console.WriteLine(response.Body);
            return Content(response.Body, "application/json");
        }

        [HttpPost("{claimPublicId}/FetchNextBestActions")]
        public async Task<IActionResult> FetchNextBestActionsAsync(
            string tenantId, string claimPublicId,
            [FromBody] FetchNextBestActionsRequest nextBestActionsRequest)
        {
            var saasTenantId = tenantId;
            var userEmail = "anamica@nomail.com";

            var step = new WorkflowDefinitionStep
            {
                Name = "DetermineClaimNextBestActions",
                Command = "DetermineClaimNextBestActions",
                Description = "DetermineClaimNextBestActions"
            };

            WorkflowDefinition wfDef = new WorkflowDefinition
            {
                SaaSTenantId = saasTenantId,
                TrigerredBy = userEmail,
                TargetEntityType = "Claim",
                ReferenceId = Guid.NewGuid().ToString(),
                TargetEntityId = claimPublicId,
                Name = "DetermineClaimNextBestActions",
                Description = "Determine Claim NextBest Actions",
                Steps = new List<WorkflowDefinitionStep> { step }
            };

            var existingNextBestActions = nextBestActionsRequest.ExistingNextBestActionsJson ?? new List<NextActionTaskDto>();

            ClaimRequestNextBestActions csReq = new ClaimRequestNextBestActions();
            csReq.WfDef = wfDef;
            csReq.existingNextBestActions = existingNextBestActions;

            var reqPayload = JsonConvert.SerializeObject(csReq);

            var staticResponse = @"
[
	{
		""TaskId"": ""T1"",
		""Title"": ""Investigate Potential Fraudulent Behavior"",
		""Description"": ""Review witness statements and surveillance footage to assess the validity of the claimant's actions during the incident. Pay special attention to the claimant's behavior before and after the fall, as described by the witness."",
		""Notes"": ""Additional witness statements suggest the claimant's behavior was inconsistent with genuine injury, indicating potential fraudulent behavior."",
		""AssignedTo"": ""Jessica Tran"",
		""Role"": ""Fraud Investigator"",
		""ConfidenceScore"": 0.92,
		""Action"": ""Update""
	},
	{
		""TaskId"": ""T3"",
		""Title"": ""Request Surveillance Footage"",
		""Description"": ""Obtain and review surveillance footage from the supermarket to verify the claimant's actions and the fall incident."",
		""Notes"": ""Footage is needed to corroborate or refute witness statements about the claimant's behavior before and during the fall."",
		""AssignedTo"": ""Michael Chen"",
		""Role"": ""Claims Adjuster"",
		""ConfidenceScore"": 0.88,
		""Action"": ""Add""
	},
	{
		""TaskId"": ""T4"",
		""Title"": ""Verify Employment and Injury History"",
		""Description"": ""Contact Dominion Packaging Co. to verify the claimant's employment status and history of reported injuries, particularly the back injury claimed to have occurred on August 30, 2025."",
		""Notes"": ""The claimant reported a work-related back injury prior to the supermarket incident, which may affect the claim's validity."",
		""AssignedTo"": ""Laura Martinez"",
		""Role"": ""Claims Investigator"",
		""ConfidenceScore"": 0.85,
		""Action"": ""Add""
	},
	{
		""TaskId"": ""T5"",
		""Title"": ""Review Medical Records for Consistency"",
		""Description"": ""Analyze medical records from both the emergency room and primary care visits to ensure consistency in the reported injuries and treatments."",
		""Notes"": ""Discrepancies in medical reports could indicate inconsistencies in the claimant's account of the injuries."",
		""AssignedTo"": ""David Lee"",
		""Role"": ""Medical Claims Analyst"",
		""ConfidenceScore"": 0.87,
		""Action"": ""Add""
	}
]";

            if (_DevTesting)
                return Content(staticResponse, "application/json");

            CSHttpResponse response;

            var request = new CSHttpRequest
            {
                Url = $"https://claimscopilotapi.azurewebsites.net/determine-claim-nextbestactions",
                AuthZType = CSHttpRequestAuthZType.None,
                Token = "",
                Payload = reqPayload
            };

            try
            {
                response = await _csHttpClient.PostJsonAsync(request);
            }
            catch (Exception ex)
            {
                // 🔥 Wrap unexpected exceptions (e.g., serialization, network issues)
                throw new OpenAIClientException("Request to OpenAI failed", ex);
            }

            if (!response.IsSuccessfull)
            {
                // 🔥 Controlled failure from CSHttpClient
                throw new OpenAIClientException($"OpenAI API error: {response.ErrorDescription}");
            }
            Console.WriteLine(response.Body);
            return Content(response.Body, "application/json");
        }

        [HttpGet("{claimPublicId}/FetchEmailTemplates")]
        public async Task<IActionResult> FetchEmailTemplatesAsync(string tenantId, string claimPublicId)
        {
            var saasTenantId = tenantId;
            var userEmail = "anamica@nomail.com";

            var step = new WorkflowDefinitionStep
            {
                Name = "DetermineCannedEmailTemplates",
                Command = "DetermineCannedEmailTemplates",
                Description = "DetermineCannedEmailTemplates"
            };

            WorkflowDefinition wfDef = new WorkflowDefinition
            {
                SaaSTenantId = saasTenantId,
                TrigerredBy = userEmail,
                TargetEntityType = "Claim",
                ReferenceId = Guid.NewGuid().ToString(),
                TargetEntityId = claimPublicId,
                Name = "DetermineCannedEmailTemplates",
                Description = "Determine Canned Email Templates",
                Steps = new List<WorkflowDefinitionStep> { step }
            };

            var staticResponse = @"
{
	""templates"": [
		{
			""templateId"": ""template_001"",
			""subject"": ""Request for Additional Information Regarding Your Claim"",
			""bodyHtml"": ""<div>\n    <p>Dear <strong>James Richardson</strong>,</p>\n    <p>We hope this message finds you well. We are currently reviewing your claim regarding the slip and fall incident that occurred on September 2, 2025, at Green Valley Supermarket. To ensure we have all necessary information, could you please provide any additional details or documentation regarding the incident and your subsequent medical treatment?</p>\n    <p>Thank you for your cooperation.</p>\n    <p>Sincerely,<br/>Green Valley Supermarkets Claims Department</p>\n</div>"",
			""recipientType"": ""Claimant""
		},
		{
			""templateId"": ""template_002"",
			""subject"": ""Follow-Up on Witness Statement"",
			""bodyHtml"": ""<div>\n    <p>Dear <strong>Sarah Connors</strong>,</p>\n    <p>Thank you for providing your statement regarding the incident involving Mr. James Richardson on September 2, 2025. Your observations have been very helpful in our ongoing investigation.</p>\n    <p>If you recall any additional details or have further information, please do not hesitate to reach out to us.</p>\n    <p>Best regards,<br/>Bill Longmire<br/>Claims Adjuster, Green Valley Supermarkets</p>\n</div>"",
			""recipientType"": ""Witness""
		},
		{
			""templateId"": ""template_003"",
			""subject"": ""Update on Your Insurance Claim"",
			""bodyHtml"": ""<div>\n    <p>Dear <strong>James Richardson</strong>,</p>\n    <p>We wanted to update you on the status of your claim following the slip and fall incident on September 2, 2025. Our team is currently reviewing all collected information, including medical reports and witness statements.</p>\n    <p>We appreciate your patience and will keep you informed of any developments.</p>\n    <p>Thank you,<br/>Green Valley Supermarkets Claims Department</p>\n</div>"",
			""recipientType"": ""Claimant""
		}
	]
}";

            if (_DevTesting)
                return Content(staticResponse, "application/json");

            var reqPayload = JsonConvert.SerializeObject(wfDef);

            CSHttpResponse response;

            var request = new CSHttpRequest
            {
                Url = $"https://claimscopilotapi.azurewebsites.net/determine-canned-emailtemplates",
                AuthZType = CSHttpRequestAuthZType.None,
                Token = "",
                Payload = reqPayload
            };

            try
            {
                response = await _csHttpClient.PostJsonAsync(request);
            }
            catch (Exception ex)
            {
                // 🔥 Wrap unexpected exceptions (e.g., serialization, network issues)
                throw new OpenAIClientException("Request to OpenAI failed", ex);
            }

            if (!response.IsSuccessfull)
            {
                // 🔥 Controlled failure from CSHttpClient
                throw new OpenAIClientException($"OpenAI API error: {response.ErrorDescription}");
            }
            Console.WriteLine(response.Body);
            return Content(response.Body, "application/json");
        }

        [HttpGet("settings")]
        public async Task<IActionResult> FetchKpiSettings(string tenantId)
        {
            ViewBag.TenantId = tenantId;
            return View("Settings");
        }

        // GET: /hiscox/kpi/list
        [HttpGet("list")]
        public async Task<IActionResult> GetKPIsAsync(string tenantId)
        {
            var kpis = await _KpiService.FetchKpisAsync(tenantId, "Claims");
            return Json(kpis.ToList()); // returns JSON to UI
        }
    }
    public class WorkflowContext
        {
            public DataInfo Data { get; set; }
            public int WorkflowExecutionId { get; set; }
            public List<WorkflowResult> Results { get; set; }
            public bool StopExecution { get; set; }
            public string LastError { get; set; }
        }
    public class DataInfo
        {
            public string BlobPath { get; set; }
            public string BlobFileName { get; set; }
        }
    public class WorkflowResult
        {
            public string CommandName { get; set; }
            public string CommandDescription { get; set; }
            public bool Success { get; set; }
            public string Message { get; set; }
            public string Exception { get; set; }
            public int AttemptCount { get; set; }
            public DateTime Timestamp { get; set; }
        }

    public class FetchNextBestActionsRequest
    {
        public List<NextActionTaskDto> ExistingNextBestActionsJson { get; set; }
    }
}

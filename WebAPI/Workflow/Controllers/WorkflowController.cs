using CS.Base.Domain.Claim;
using CS.Base.Domain.ClassificationAI;
using CS.Base.Domain.DocumentAI.Interfaces;
using CS.Base.Entities.Workflow;
using CS.Base.Enums;
using CS.Base.Interfaces.Storage;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Graph.Models.IdentityGovernance;
using CS.Base.Helpers.Workflow;
using System.Text.Json;
using CS.Base.Interfaces.DocumentAI;
using CS.Base.Interfaces.DocumentPreProcessing;
using CS.Base.Interfaces.Workflow;
using CS.Base.Domain.Workflow;
using System.Threading;
using Azure.Messaging.ServiceBus;
using Newtonsoft.Json;
using Microsoft.Azure.Amqp.Framing;

namespace Workflow.Controllers
{
    [ApiController]
    public class WorkflowController : ControllerBase
    {
        private readonly ILogger<WorkflowController> _logger;
        private readonly IWorkflowAuditService _workflowAuditService;
        private readonly IWorkflowExecutionReader _executionReader;
        private readonly ServiceBusClient _serviceBusClient;
        private readonly IConfiguration _config;
        public WorkflowController(
            ILogger<WorkflowController> logger
            , IStorageService blobStorageService
            , IWorkflowAuditService workflowAuditService            
            , IWorkflowExecutionReader executionReader
            , IConfiguration config            
            , ServiceBusClient serviceBusClient
            )
        {
            _logger = logger;
            _config = config;
            _workflowAuditService = workflowAuditService;
            _executionReader = executionReader;
            _serviceBusClient = serviceBusClient;            
        }

        [HttpPost("run")]
        public async Task<IActionResult> RunWorkflow([FromBody] WorkflowDefinition wfDef, CancellationToken cancellationToken)
        {
            if (wfDef == null || wfDef.Steps == null || wfDef.Steps.Count == 0)
                return BadRequest("Invalid workflow definition");

            _logger.LogInformation("MVC Workflow: received workflow '{WorkflowName}'", wfDef.Name);

            // ------------------------------------------------------------
            // 1️ Validate workflow type (same as Queue)
            // ------------------------------------------------------------
            if (!Enum.TryParse<WorkflowType>(wfDef.Name, out var workflowType))
            {
                return BadRequest($"WorkflowType '{wfDef.Name}' is invalid.");
            }

            // ------------------------------------------------------------
            // 2️ Create Workflow Execution row
            // ------------------------------------------------------------

            var (rowKey, publicId, steps) =
                await _workflowAuditService.CreateWorkflowAsync(
                    wfDef.SaaSTenantId,
                    wfDef.TrigerredBy,
                    wfDef.ReferenceId,
                    wfDef.TargetEntityType,
                    wfDef.TargetEntityId,
                    WorkflowType.ClassifyDocument,
                    wfDef.Description,
                    wfDef.Steps.Count,
                    JsonConvert.SerializeObject(wfDef));

            _logger.LogInformation("MVC Workflow: created WorkflowExecution {PublicId} with steps: \n{steps}", publicId, steps);

            var queuePayload = new WorkflowQueueMessage
            {
                WorkflowExecutionPublicId = publicId,
                WorkflowExecutionRowKey = rowKey,
                WorkflowDefinition = wfDef
            };

            string workflowQueueMessage = JsonConvert.SerializeObject(queuePayload);

            // ------------------------------------------------------------
            // 3️⃣ STEP SOURCE: JsonWorkflowStepSource
            // ------------------------------------------------------------

            bool shouldRunSync = wfDef.ExecutionMode switch
            {
                WorkflowExecutionMode.Sync => true,
                WorkflowExecutionMode.Async => false
            };

            // ------------------------------------------------------------
            // 4️⃣ RUN via WorkflowEngine
            // ------------------------------------------------------------
            if (shouldRunSync)
            {
                // ---- SYNC EXECUTION ----

                /*await _workflowEngine.RunAsync(
                    wfDef,
                    stepSource,
                    publicId);

                return Ok(new
                {
                    WorkflowExecutionId = publicId,
                    Status = "Completed",
                    Mode = "Sync"
                });*/
            }
            else
            {
                // ---- ASYNC EXECUTION ----
                var sender = _serviceBusClient.CreateSender(_config["ServiceBus:QueueName"]);

                //var sbMessage = new ServiceBusMessage(message);
                var sbMessage = new ServiceBusMessage(workflowQueueMessage)
                {
                    MessageId = publicId
                };

                await sender.SendMessageAsync(sbMessage);

                var model = await _executionReader.GetExecutionDetailsAsync(wfDef.SaaSTenantId, publicId);

                return Accepted(new
                {
                    Status = "Submitted",
                    Mode = "Async",
                    Log = model
                });
            }

            // ------------------------------------------------------------
            // 5️⃣ Return success
            // ------------------------------------------------------------
            return Ok(new
            {
                Status = "Submitted"
            });
        }

        [HttpGet("{saaSTenantId}/{workflowExecutionPublicId}/steps")]
        public async Task<IActionResult> GetWorkflowSteps(
            [FromRoute] string workflowExecutionPublicId, [FromRoute] string saaSTenantId)
        {
            var model = await _executionReader.GetExecutionDetailsAsync(saaSTenantId, workflowExecutionPublicId);

            return Ok(model);

            if (string.IsNullOrWhiteSpace(workflowExecutionPublicId))
                return BadRequest("workflowExecutionId is required.");

            if (string.IsNullOrWhiteSpace(saaSTenantId))
                return BadRequest("saaSTenantId is required.");

            var steps = await _workflowAuditService
                .GetWorkflowSteps(saaSTenantId, workflowExecutionPublicId);

            if (steps == null || !steps.Any())
                return NotFound(new
                {
                    Message = "No workflow steps found.",
                    WorkflowExecutionId = workflowExecutionPublicId,
                    SaaSTenantId = saaSTenantId
                });

            // Order steps by StepOrder for UI
            var ordered = steps.OrderBy(s => s.StepOrder);

            return Ok(new
            {
                WorkflowExecutionId = workflowExecutionPublicId,
                SaaSTenantId = saaSTenantId,
                StepCount = ordered.Count(),
                Steps = ordered
            });
        }

        [HttpPost("textextract-agent")]
        public async Task<IActionResult> ExtractTextAsync([FromBody] WorkflowDefinition workflowDefinition)
        {
            (string rowKey, string publicId) =
                await _workflowAuditService.CreateWorkflowExecutionAsync(
                    workflowDefinition.SaaSTenantId,
                    workflowDefinition.TrigerredBy,
                    workflowDefinition.ReferenceId,
                    workflowDefinition.TargetEntityType,
                    workflowDefinition.TargetEntityId,
                    WorkflowType.ClassifyDocument,
                    workflowDefinition.Description,
                    workflowDefinition.Steps.Count,
                    JsonConvert.SerializeObject(workflowDefinition));

            var context = new WorkflowContext();
            var allTexts = new List<string>();

            foreach (var step in workflowDefinition.Steps)
            {
                //await _commandExecutor.ExecuteStepAsync(step, workflowDefinition, publicId, context, allTexts, null, null);
            }

            string extractedText = context.Get<string>("ExtractedText");
            return Ok(context);
        }

        [HttpPost("fnol-agent")]
        public async Task<IActionResult> ExtractClaimAsync([FromBody] WorkflowDefinition workflowDefinition)
        {
            (string rowKey, string publicId) =
                    await _workflowAuditService.CreateWorkflowExecutionAsync(
                        saaSTenantId: workflowDefinition.SaaSTenantId
                        , createdBy: workflowDefinition.TrigerredBy
                        , referenceId: workflowDefinition.ReferenceId
                        , targetEntityType: workflowDefinition.TargetEntityType
                        , targetEntityId: workflowDefinition.TargetEntityId
                        , workflowType: WorkflowType.ClassifyDocument
                        , description: workflowDefinition.Description
                        , totalSteps: workflowDefinition.Steps.Count
                        , payload: JsonConvert.SerializeObject(workflowDefinition));

            _logger.LogInformation($"" +
                    $"Created workflow instance " +
                    $"| RowKey = {rowKey}" +
                    $"| RowKey = {publicId}");

            var allTexts = new List<string>();
            string claimText = string.Empty;

            string blobPath = string.Empty;
            string fileName = string.Empty;
            Dictionary<string, string> extractInputs = new();

            ClaimScore claimScore = new();

            // 1️ Instantiate & Initialize workflow object
            var commandWorkflow = new CommandWorkflow(workflowDefinition.SaaSTenantId, rowKey, _workflowAuditService);

            // 2 Initialize workflow object
            var context = new WorkflowContext();

            foreach (var step in workflowDefinition.Steps)
            {
                switch (step.Name)
                {
                    case "ExtractDocumentText":
                        
                        extractInputs = step.Inputs;
                        blobPath = step.GetInput("BlobPath");
                        fileName = step.GetInput("FileName");

                        context.Set("BlobPath", blobPath);
                        context.Set("BlobFileName", fileName);

                        /*var azDocExtCmd = new AzureDocumentExtractionCommand(
                            workflowDefinition.SaaSTenantId
                            , publicId
                            , workflowDefinition.Description
                            , _strategyFactory
                            , _workflowAuditService
                            , _blobStorageService
                        );

                        await azDocExtCmd.ExecuteAsync(context);*/
                        var tempClaimText = context.Get<string>("ExtractedText");

                        // Add a header per doc so LLM knows boundaries
                        allTexts.Add($"### Document: {fileName}\n\n{tempClaimText}");

                        break;

                    case "CreateClaimFromDocument":
                        
                        claimText = string.Join(
                            $"{Environment.NewLine}{Environment.NewLine}--- END OF DOCUMENT ---{Environment.NewLine}{Environment.NewLine}",
                            allTexts);

                        context.Set("EstimateExtractedText", claimText);

                        /*var fnolCommand = new ExtractClaimFNOLAsJSONCommand(
                            workflowDefinition.SaaSTenantId, publicId
                            , workflowDefinition.TargetEntityId
                            , workflowDefinition.Description
                            , _workflowAuditService, _openAIExtractFNOLClient, _claimService);

                        // Execute (will log BeforeExecute, AfterExecute, etc.)
                        await fnolCommand.ExecuteAsync(context);*/

                        Console.WriteLine(JsonConvert.SerializeObject(context));

                        break;

                    case "IndexDocument":

                        /*var pinconeCommand = new PineconeCommand(
                            workflowDefinition.SaaSTenantId, publicId
                            , ""
                            , workflowDefinition.TargetEntityId
                            , _workflowAuditService, _pineconeRagService);

                        // Execute (will log BeforeExecute, AfterExecute, etc.)
                        await pinconeCommand.ExecuteAsync(context);*/

                        Console.WriteLine(JsonConvert.SerializeObject(context));

                        break;
                }
            }

            return Ok();
        }

        [HttpPost("calculate-claim-metrics")]
        public async Task<IActionResult> CalculateClaimMetricsAsync([FromBody] ClaimScoreRequest claimScoreRequest)
        {
            var workflowDefinition = claimScoreRequest.WfDef;
            var metricSchemas = claimScoreRequest.MetricSchemas;

            (string rowKey, string publicId) =
                await _workflowAuditService.CreateWorkflowExecutionAsync(
                    workflowDefinition.SaaSTenantId,
                    workflowDefinition.TrigerredBy,
                    workflowDefinition.ReferenceId,
                    workflowDefinition.TargetEntityType,
                    workflowDefinition.TargetEntityId,
                    WorkflowType.ClassifyDocument,
                    workflowDefinition.Description,
                    workflowDefinition.Steps.Count,
                    JsonConvert.SerializeObject(workflowDefinition));

            var context = new WorkflowContext();
            var allTexts = new List<string>();

            foreach (var step in workflowDefinition.Steps)
            {
               // await _commandExecutor.ExecuteStepAsync(step, workflowDefinition, publicId, context, null, metricSchemas, null);
            }
            ClaimScore claimScore = context.Get<ClaimScore>("ClaimScore");

            /*await _claimService.StoreClaimMetricsAsync(
                workflowDefinition.SaaSTenantId, workflowDefinition.TrigerredBy
                , JsonConvert.SerializeObject(claimScore), workflowDefinition.TargetEntityId);*/

            return Ok(claimScore);
        }

        [HttpPost("determine-claim-nextbestactions")]
        public async Task<IActionResult> DetermineClaimNextBestActionsAsync([FromBody] ClaimRequestNextBestActions claimRequestNextBestActions)
        {
            var workflowDefinition = claimRequestNextBestActions.WfDef;
            var existingNextBestActions = claimRequestNextBestActions.existingNextBestActions;

            (string rowKey, string publicId) =
                await _workflowAuditService.CreateWorkflowExecutionAsync(
                    workflowDefinition.SaaSTenantId,
                    workflowDefinition.TrigerredBy,
                    workflowDefinition.ReferenceId,
                    workflowDefinition.TargetEntityType,
                    workflowDefinition.TargetEntityId,
                    WorkflowType.ClaimNextBestActions,
                    workflowDefinition.Description,
                    workflowDefinition.Steps.Count,
                    JsonConvert.SerializeObject(workflowDefinition));

            var context = new WorkflowContext();
            var allTexts = new List<string>();

            foreach (var step in workflowDefinition.Steps)
            {
                //await _commandExecutor.ExecuteStepAsync(step, workflowDefinition, publicId, context, null, null, existingNextBestActions);
            }
            NextActionDeltaDto nextBestActionsDeltaList = context.Get<NextActionDeltaDto>("NextBestActionsDelta");

            Console.WriteLine(JsonConvert.SerializeObject(nextBestActionsDeltaList));

            foreach (var change in nextBestActionsDeltaList.Changes)
            {
                switch (change.Action)
                {
                    case "Add":
                        // Only add if it doesn’t already exist
                        if (!existingNextBestActions.Any(t => t.TaskId == change.TaskId))
                        {
                            existingNextBestActions.Add(change);
                        }
                        break;

                    case "Update":
                        var toUpdate = existingNextBestActions.FirstOrDefault(t => t.TaskId == change.TaskId);
                        if (toUpdate != null)
                        {
                            // Preserve old values if the LLM left them null/empty
                            toUpdate.Title = string.IsNullOrWhiteSpace(change.Title) ? toUpdate.Title : change.Title;
                            toUpdate.Description = string.IsNullOrWhiteSpace(change.Description) ? toUpdate.Description : change.Description;
                            toUpdate.Notes = string.IsNullOrWhiteSpace(change.Notes) ? toUpdate.Notes : change.Notes;
                            toUpdate.AssignedTo = string.IsNullOrWhiteSpace(change.AssignedTo) ? toUpdate.AssignedTo : change.AssignedTo;
                            toUpdate.Role = string.IsNullOrWhiteSpace(change.Role) ? toUpdate.Role : change.Role;
                            toUpdate.ConfidenceScore = change.ConfidenceScore > 0 ? change.ConfidenceScore : toUpdate.ConfidenceScore;
                            toUpdate.Action = "Update";
                            //toUpdate.Status = string.IsNullOrWhiteSpace(change.Status) ? toUpdate.Status : change.Status;
                        }
                        break;

                    case "Remove":
                        /* Removed because this was not being recieved in UI */
                        //existingNextBestActions.RemoveAll(t => t.TaskId == change.TaskId);
                        var toDelete = existingNextBestActions.FirstOrDefault(t => t.TaskId == change.TaskId);
                        if (toDelete != null)
                        {
                            // Preserve old values if the LLM left them null/empty
                            toDelete.Title = string.IsNullOrWhiteSpace(change.Title) ? toDelete.Title : change.Title;
                            toDelete.Description = string.IsNullOrWhiteSpace(change.Description) ? toDelete.Description : change.Description;
                            toDelete.Notes = string.IsNullOrWhiteSpace(change.Notes) ? toDelete.Notes : change.Notes;
                            toDelete.AssignedTo = string.IsNullOrWhiteSpace(change.AssignedTo) ? toDelete.AssignedTo : change.AssignedTo;
                            toDelete.Role = string.IsNullOrWhiteSpace(change.Role) ? toDelete.Role : change.Role;
                            toDelete.ConfidenceScore = change.ConfidenceScore > 0 ? change.ConfidenceScore : toDelete.ConfidenceScore;
                            toDelete.Action = "Remove";
                            //toUpdate.Status = string.IsNullOrWhiteSpace(change.Status) ? toUpdate.Status : change.Status;
                        }
                        break;
                        break;
                }
            }

            return Ok(existingNextBestActions);
        }

        [HttpPost("determine-canned-emailtemplates")]
        public async Task<IActionResult> DetermineCannedEmailTemplatesAsync([FromBody] WorkflowDefinition workflowDefinition)
        {
            (string rowKey, string publicId) =
                await _workflowAuditService.CreateWorkflowExecutionAsync(
                    workflowDefinition.SaaSTenantId,
                    workflowDefinition.TrigerredBy,
                    workflowDefinition.ReferenceId,
                    workflowDefinition.TargetEntityType,
                    workflowDefinition.TargetEntityId,
                    WorkflowType.ClassifyDocument,
                    workflowDefinition.Description,
                    workflowDefinition.Steps.Count,
                    JsonConvert.SerializeObject(workflowDefinition));

            var context = new WorkflowContext();
            var allTexts = new List<string>();

            foreach (var step in workflowDefinition.Steps)
            {
                //await _commandExecutor.ExecuteStepAsync(step, workflowDefinition, publicId, context, null, null, null);
            }
            EmailTemplatesDto emailTemplatesDto = context.Get<EmailTemplatesDto>("EmailTemplatesDto");

            return Ok(emailTemplatesDto);
        }
        
        [HttpPost("document-pipeline")]
        public async Task<IActionResult> ProcessDocumentAsync([FromBody] WorkflowDefinition wfDef)
        {
            (string rowKey, string publicId) =
                await _workflowAuditService.CreateWorkflowExecutionAsync(
                    wfDef.SaaSTenantId,
                    wfDef.TrigerredBy,
                    wfDef.ReferenceId,
                    wfDef.TargetEntityType,
                    wfDef.TargetEntityId,
                    WorkflowType.ClassifyDocument,
                    wfDef.Description,
                    wfDef.Steps.Count,
                    JsonConvert.SerializeObject(wfDef));

            var context = new WorkflowContext();

            /*IEnumerable<WorkflowExecutionStepEntity> workflowSteps =
                await _workflowAuditService.GetWorkflowSteps(wfDef.SaaSTenantId, wfDef.ReferenceId);

            foreach(WorkflowExecutionStepEntity wkfStep in workflowSteps)
            {
                context.CurrentWorkflowExecutionStepPublicId = wkfStep.PublicId;
                WorkflowDefinitionStep step =
                    new WorkflowDefinitionStep
                    {
                        Inputs = JsonConvert.DeserializeObject<Dictionary<string, string>>(wkfStep.InputsJson),
                        Name = wkfStep.StepName
                    };
                await _commandExecutor.ExecuteStepAsync(step, wfDef, publicId, context, null, null, null);
            }*/

            return Ok();

            /*foreach (var step in wfDef.Steps)
            {
                await _commandExecutor.ExecuteStepAsync(step, wfDef, publicId, context, null, null, null);
            }*/
        }

        [HttpPost("check-coverage")]
        public async Task<IActionResult> CheckCoverageAsync([FromBody] WorkflowDefinition workflowDefinition)
        {
            (string rowKey, string publicId) =
                    await _workflowAuditService.CreateWorkflowExecutionAsync(
                        saaSTenantId: workflowDefinition.SaaSTenantId
                        , createdBy: workflowDefinition.TrigerredBy
                        , referenceId: workflowDefinition.ReferenceId
                        , targetEntityType: workflowDefinition.TargetEntityType
                        , targetEntityId: workflowDefinition.TargetEntityId
                        , workflowType: WorkflowType.ClassifyDocument
                        , description: workflowDefinition.Description
                        , totalSteps: workflowDefinition.Steps.Count
                        , payload: JsonConvert.SerializeObject(workflowDefinition));

            _logger.LogInformation($"" +
                    $"Created workflow instance " +
                    $"| RowKey = {rowKey}" +
                    $"| RowKey = {publicId}");

            var allTexts = new List<string>();

            string blobPath = string.Empty;
            string fileName = string.Empty;
            Dictionary<string, string> extractInputs = new();

            ClaimScore claimScore = new();

            // 1️ Instantiate & Initialize workflow object
            var commandWorkflow = new CommandWorkflow(workflowDefinition.SaaSTenantId, rowKey, _workflowAuditService);

            // 2 Initialize workflow object
            var context = new WorkflowContext();

            foreach (var step in workflowDefinition.Steps)
            {
                switch (step.Name)
                {
                    case "ExtractDocumentText":
                        extractInputs = step.Inputs;
                        blobPath = step.GetInput("BlobPath");
                        fileName = step.GetInput("FileName");

                        var path = $"{workflowDefinition.SaaSTenantId}/Claims/{workflowDefinition.TargetEntityId}/documents";

                        context.Set("BlobPath", blobPath);
                        context.Set("BlobFileName", fileName);

                        /*var azDocExtCmd = new AzureDocumentExtractionCommand(
                            workflowDefinition.SaaSTenantId
                            , publicId
                            , workflowDefinition.Description
                            , _strategyFactory
                            , _workflowAuditService
                            , _blobStorageService
                        );

                        await azDocExtCmd.ExecuteAsync(context);*/
                        var tempClaimText = context.Get<string>("ExtractedText");
                        
                        // Add a header per doc so LLM knows boundaries
                        allTexts.Add($"### Document: {fileName}\n\n{tempClaimText}");

                        break;

                    case "CalculateClaimScore":
                        string claimText = string.Join(
                            $"{Environment.NewLine}{Environment.NewLine}--- END OF DOCUMENT ---{Environment.NewLine}{Environment.NewLine}",
                            allTexts);

                        context.Set("ClaimText", claimText);

                        /*var clmScrCommand = new CoverageCheck(
                                        workflowDefinition.SaaSTenantId, publicId
                                        , workflowDefinition.TargetEntityId
                                        , workflowDefinition.Description
                                        , _workflowAuditService, _openAIExtractFNOLClient, _claimService, null);

                        await clmScrCommand.ExecuteAsync(context);*/

                        Console.WriteLine(JsonConvert.SerializeObject(context));
                        claimScore = context.Get<ClaimScore>("ClaimScore");

                        break;
                }
            }

            return Ok(JsonConvert.SerializeObject(claimScore));
        }

        [HttpPost("witness-agent")]
        public async Task<IActionResult> WitnessVerificationAsync([FromBody] WorkflowDefinition workflowDefinition)
        {
            (string rowKey, string publicId) =
                    await _workflowAuditService.CreateWorkflowExecutionAsync(
                        saaSTenantId: workflowDefinition.SaaSTenantId
                        , createdBy: workflowDefinition.TrigerredBy
                        , referenceId: workflowDefinition.ReferenceId
                        , targetEntityType: workflowDefinition.TargetEntityType
                        , targetEntityId: workflowDefinition.TargetEntityId
                        , workflowType: WorkflowType.ClassifyDocument
                        , description: workflowDefinition.Description
                        , totalSteps: workflowDefinition.Steps.Count
                        , payload: JsonConvert.SerializeObject(workflowDefinition));

            _logger.LogInformation($"" +
                    $"Created workflow instance " +
                    $"| RowKey = {rowKey}" +
                    $"| RowKey = {publicId}");

            var allTexts = new List<string>();

            string blobPath = string.Empty;
            string fileName = string.Empty;
            Dictionary<string, string> extractInputs = new();

            ClaimScore claimScore = new();

            // 1️ Instantiate & Initialize workflow object
            var commandWorkflow = new CommandWorkflow(workflowDefinition.SaaSTenantId, rowKey, _workflowAuditService);

            // 2 Initialize workflow object
            var context = new WorkflowContext();

            foreach (var step in workflowDefinition.Steps)
            {
                switch (step.Name)
                {
                    case "ExtractDocumentText":
                        extractInputs = step.Inputs;
                        blobPath = step.GetInput("BlobPath");
                        fileName = step.GetInput("FileName");

                        context.Set("BlobPath", blobPath);
                        context.Set("BlobFileName", fileName);

                        /*var azDocExtCmd = new AzureDocumentExtractionCommand(
                            workflowDefinition.SaaSTenantId
                            , publicId
                            , workflowDefinition.Description
                            , _strategyFactory
                            , _workflowAuditService
                            , _blobStorageService
                        );

                        await azDocExtCmd.ExecuteAsync(context);*/
                        var tempClaimText = context.Get<string>("ExtractedText");

                        // Add a header per doc so LLM knows boundaries
                        allTexts.Add($"### Document: {fileName}\n\n{tempClaimText}");

                        break;

                    case "CalculateClaimScore":
                        string claimText = string.Join(
                            $"{Environment.NewLine}{Environment.NewLine}--- END OF DOCUMENT ---{Environment.NewLine}{Environment.NewLine}",
                            allTexts);

                        context.Set("ClaimText", claimText);

                        /*var clmScrCommand = new WitnessStatementAssessment(
                                        workflowDefinition.SaaSTenantId, publicId
                                        , workflowDefinition.TargetEntityId
                                        , workflowDefinition.Description
                                        , _workflowAuditService, _openAIExtractFNOLClient, _claimService);

                        await clmScrCommand.ExecuteAsync(context);*/

                        Console.WriteLine(JsonConvert.SerializeObject(context));
                        claimScore = context.Get<ClaimScore>("ClaimScore");

                        break;
                }
            }

            return Ok(JsonConvert.SerializeObject(claimScore));
        }

        [HttpPost("subrogation-agent")]
        public async Task<IActionResult> SubrogationAssessmentAsync([FromBody] WorkflowDefinition workflowDefinition)
        {
            (string rowKey, string publicId) =
                    await _workflowAuditService.CreateWorkflowExecutionAsync(
                        saaSTenantId: workflowDefinition.SaaSTenantId
                        , createdBy: workflowDefinition.TrigerredBy
                        , referenceId: workflowDefinition.ReferenceId
                        , targetEntityType: workflowDefinition.TargetEntityType
                        , targetEntityId: workflowDefinition.TargetEntityId
                        , workflowType: WorkflowType.ClassifyDocument
                        , description: workflowDefinition.Description
                        , totalSteps: workflowDefinition.Steps.Count
                        , payload: JsonConvert.SerializeObject(workflowDefinition));

            _logger.LogInformation($"" +
                    $"Created workflow instance " +
                    $"| RowKey = {rowKey}" +
                    $"| RowKey = {publicId}");

            var allTexts = new List<string>();

            string blobPath = string.Empty;
            string fileName = string.Empty;
            Dictionary<string, string> extractInputs = new();

            ClaimScore claimScore = new();

            // 1️ Instantiate & Initialize workflow object
            var commandWorkflow = new CommandWorkflow(workflowDefinition.SaaSTenantId, rowKey, _workflowAuditService);

            // 2 Initialize workflow object
            var context = new WorkflowContext();

            foreach (var step in workflowDefinition.Steps)
            {
                switch (step.Name)
                {
                    case "ExtractDocumentText":
                        extractInputs = step.Inputs;
                        blobPath = step.GetInput("BlobPath");
                        fileName = step.GetInput("FileName");

                        context.Set("BlobPath", blobPath);
                        context.Set("BlobFileName", fileName);

                       /* var azDocExtCmd = new AzureDocumentExtractionCommand(
                            workflowDefinition.SaaSTenantId
                            , publicId
                            , workflowDefinition.Description
                            , _strategyFactory
                            , _workflowAuditService
                            , _blobStorageService
                        );

                        await azDocExtCmd.ExecuteAsync(context);*/
                        var tempClaimText = context.Get<string>("ExtractedText");

                        // Add a header per doc so LLM knows boundaries
                        allTexts.Add($"### Document: {fileName}\n\n{tempClaimText}");

                        break;

                    case "CalculateClaimScore":
                        string claimText = string.Join(
                            $"{Environment.NewLine}{Environment.NewLine}--- END OF DOCUMENT ---{Environment.NewLine}{Environment.NewLine}",
                            allTexts);

                        context.Set("ClaimText", claimText);

                        /*var clmScrCommand = new SubrogationStatementAssessment(
                                        workflowDefinition.SaaSTenantId, publicId
                                        , workflowDefinition.TargetEntityId
                                        , workflowDefinition.Description
                                        , _workflowAuditService, _openAIExtractFNOLClient, _claimService);

                        await clmScrCommand.ExecuteAsync(context);*/

                        Console.WriteLine(JsonConvert.SerializeObject(context));
                        claimScore = context.Get<ClaimScore>("ClaimScore");

                        break;
                }
            }

            return Ok(JsonConvert.SerializeObject(claimScore));
        }

        [HttpGet("{saasTenantId}/{documentPublicId}/{referenceId}/Status")]
        public async Task<IActionResult> ClaimCopilotReferenceIdRefreshAsync(string saasTenantId, string documentPublicId, string? referenceId)
        {
            var workflows =
                await _workflowAuditService.GetWorkflowExecutionsWithStepsAsync(
                    tenantId: saasTenantId, referenceId: referenceId, targetEntityId: documentPublicId, null, null);

            var j = JsonConvert.SerializeObject(workflows);

            return Ok(j);
        }
    }
    public class DemoClassificationRequest
    {
        public string? SaaSTenantId { get; set; }
        public string Text { get; set; } = default!;
    }
}

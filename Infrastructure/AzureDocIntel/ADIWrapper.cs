using Azure;
using Azure.AI.DocumentIntelligence;
using CS.Base.Domain.AzureDocIntel;
using CS.Base.Domain.Billing.Interfaces;
using CS.Base.Domain.Common;
using CS.Base.Domain.DocumentExtraction;
using CS.Base.Domain.PDF;
using CS.Base.Interfaces.AzureDocIntel;
using CS.Base.Interfaces.Common;
using CS.Base.Interfaces.Llm;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace CS.Infra.AzureDocIntel
{
    public class ADIWrapper
    {
        private readonly DocumentIntelligenceClient _docIntelclient;
        private readonly ILogger<ADIWrapper> _logger;
        private readonly AzureDocIntelWrapperOptions _options;

        private readonly IDocumentIntelligenceCostCalculator _costCalculator;
        private readonly IProcessingUsageTracker _usageTracker;
        private readonly IAIExecutionContextAccessor _aiContext;
        private readonly ITenantWalletService _tenantWalletService;
        private readonly ITenantBalanceService _tenantBalanceService;
        public ADIWrapper(
            AzureDocIntelWrapperOptions options
            , ILogger<ADIWrapper> logger
            , IDocumentIntelligenceCostCalculator costCalculator
            , IProcessingUsageTracker usageTracker
            , ITenantWalletService tenantWalletService
            , IAIExecutionContextAccessor aiContext
            , ITenantBalanceService tenantBalanceService)
        {
            var credential = new AzureKeyCredential(options.ApiKey);
            _docIntelclient = new DocumentIntelligenceClient(options.Endpoint, credential);
            _logger = logger;
            _costCalculator = costCalculator;
            _usageTracker = usageTracker;
            _aiContext = aiContext;
            _tenantBalanceService = tenantBalanceService;
            _tenantWalletService = tenantWalletService;
        }
        /// <summary>
        /// Analyze a document at a URI (e.g., blob SAS uri).
        /// </summary>
        public async Task<AnalyzeResult> AnalyzeDocumentFromUriAsync(
            Uri documentUri,
            string modelId,
            CancellationToken cancellationToken = default)
        {
            if (documentUri == null) throw new ArgumentNullException(nameof(documentUri));
            if (string.IsNullOrWhiteSpace(modelId)) throw new ArgumentNullException(nameof(modelId));

            AnalyzeDocumentOptions analyzeDocumentOptions =
                new AnalyzeDocumentOptions(modelId: modelId, uriSource: documentUri);
            analyzeDocumentOptions.OutputContentFormat = DocumentContentFormat.Markdown;
            analyzeDocumentOptions.Locale = "en";
            /*var fields = new[] { "Court", "CaseNumber" };
            foreach (var f in fields)
            {
                analyzeDocumentOptions.QueryFields.Add(f);
            }*/

            string operationId = Guid.NewGuid().ToString("D");
            _logger.LogInformation("Starting analysis op {OpId} model={Model} uri={Uri}", operationId, modelId, documentUri);

            for (int attempt = 1; ; attempt++)
            {
                try
                {
                    var operation = await _docIntelclient.AnalyzeDocumentAsync(
                        WaitUntil.Completed, 
                        analyzeDocumentOptions, 
                        cancellationToken: cancellationToken);

                    //ProgressChanged?.Invoke(new AnalyzeProgress(operationId, 100, "Succeeded"));

                    //Console.WriteLine(operation.Value.Content);

                    var result = operation.Value;

                    // Loop pages
                    foreach (var page in result.Pages)
                    {
                        Console.WriteLine($"\n===== PAGE {page.PageNumber} =====");

                        for (int i = 0; i < page.Lines.Count; i++)
                        {
                            DocumentLine line = page.Lines[i];
                            Console.WriteLine($"  Line {i} has content: '{line.Content}'.");
                        }

                        // Find tables belonging to this page
                        var tablesOnPage = result.Tables
                            .Where(t => t.BoundingRegions.Any(br => br.PageNumber == page.PageNumber));

                        foreach (var table in tablesOnPage)
                        {
                            Console.WriteLine($"\n--- Table (Rows: {table.RowCount}, Cols: {table.ColumnCount}) ---");

                            // Print table cells by rows & columns
                            for (int r = 0; r < table.RowCount; r++)
                            {
                                var rowValues = new List<string>();

                                for (int c = 0; c < table.ColumnCount; c++)
                                {
                                    var cell = table.Cells.FirstOrDefault(x => x.RowIndex == r && x.ColumnIndex == c);
                                    rowValues.Add(cell?.Content ?? "");
                                }

                                Console.WriteLine(string.Join(" | ", rowValues));
                            }
                        }
                    }

                    int pageCount = result?.Pages?.Count ?? 0;
                    _logger.LogInformation("Analysis op {OpId} completed: pages={Pages} model={Model}", operationId, pageCount, modelId);

                    /*if (_persister != null)J
                    {
                        try
                        {
                            string json = JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = false });
                            await _persister.PersistAsync(operationId, modelId, json, pageCount, cancellationToken);
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex, "Failed to persist analyze result for op {OpId}", operationId);
                        }
                    }*/

                    return result!;
                }
                catch (RequestFailedException rfe) /*when (IsTransient(rfe) && attempt <= _options.MaxRetries)*/
                {
                    _logger.LogError(rfe, "Analysis op {OpId} failed permanently", operationId);
                    /*var delay = BackoffDelay(attempt);
                    _logger.LogWarning(rfe, "Transient request failure - attempt {Attempt}/{MaxRetries}. Retrying after {Delay}s", attempt, _options.MaxRetries, delay.TotalSeconds);
                    ProgressChanged?.Invoke(new AnalyzeProgress(operationId, null, $"Retrying ({attempt})"));
                    await Task.Delay(delay, cancellationToken);*/
                }
                catch (Exception ex) when (attempt <= _options.MaxRetries)
                {
                    _logger.LogError(ex, "Analysis op {OpId} failed permanently", operationId);
                    /*var delay = BackoffDelay(attempt);
                    _logger.LogWarning(ex, "Unexpected error - attempt {Attempt}/{MaxRetries}. Retrying after {Delay}s", attempt, _options.MaxRetries, delay.TotalSeconds);
                    ProgressChanged?.Invoke(new AnalyzeProgress(operationId, null, $"Retrying ({attempt})"));
                    await Task.Delay(delay, cancellationToken);*/
                }
                catch (Exception finalEx)
                {
                    _logger.LogError(finalEx, "Analysis op {OpId} failed permanently", operationId);
                    throw;
                }
            }
        }
        public async Task<List<PageTextResult>> ExtractTextByPageFromPdfUrlAsync(
            Uri documentUri,
            string modelId,
            int startPage,
            CancellationToken cancellationToken = default)
        {
            if (documentUri == null) throw new ArgumentNullException(nameof(documentUri));
            if (string.IsNullOrWhiteSpace(modelId)) throw new ArgumentNullException(nameof(modelId));

            AnalyzeDocumentOptions analyzeDocumentOptions =
                new AnalyzeDocumentOptions(modelId: modelId, uriSource: documentUri);
            analyzeDocumentOptions.OutputContentFormat = DocumentContentFormat.Markdown;
            analyzeDocumentOptions.Locale = "en";

            string operationId = Guid.NewGuid().ToString("D");
            _logger.LogInformation("Starting analysis op {OpId} model={Model} uri={Uri}", operationId, modelId, documentUri);

            int pageCount = 0;
            var results = new List<PageTextResult>(pageCount);

            for (int attempt = 1; ; attempt++)
            {
                try
                {
                    var operation = await _docIntelclient.AnalyzeDocumentAsync(
                        WaitUntil.Completed,
                        analyzeDocumentOptions,
                        cancellationToken: cancellationToken);

                    //ProgressChanged?.Invoke(new AnalyzeProgress(operationId, 100, "Succeeded"));

                    //Console.WriteLine(operation.Value.Content);

                    var result = operation.Value;
                    int i = 1;

                    if (result.Pages != null && result.Pages.Count > 0)
                    {
                        /* START: itextCode */

                        pageCount = result.Pages.Count;

                        foreach (var docIntelPage in result.Pages)
                        {
                            string rawText;

                            if (docIntelPage.Lines != null && docIntelPage.Lines.Count > 0)
                            {
                                // Case 1: Use Lines
                                rawText = string.Join(Environment.NewLine, docIntelPage.Lines.Select(l => l.Content));
                            }
                            else if (docIntelPage.Words != null && docIntelPage.Words.Count > 0)
                            {
                                // Case 3: Join words when no lines/paragraphs
                                rawText = string.Join(" ", docIntelPage.Words.Select(w => w.Content));
                            }
                            else
                            {
                                // Case 4: Fall back to overall Content
                                rawText = result.Content ?? string.Empty;
                            }

                            var cleanText = rawText?.Trim() ?? "";

                            int globalPage = startPage + (i - 1);

                            // Add a clear page header for LLM consumption
                            string header = $"📄 Page {globalPage}\n-----------------------\n";
                            string pageText = header + cleanText;

                            results.Add(new PageTextResult
                            {
                                PageNumber = globalPage,
                                Text = pageText?.Trim() ?? ""
                            });
                            
                            i++;
                        }

                        /* END: itextCode */
                    }

                    _logger.LogInformation("Analysis op {OpId} completed: pages={Pages} model={Model}", operationId, pageCount, modelId);

                    TrackUsage(modelId, pageCount, operation: "AnalyzeDocument", result);

                    return results;

                    // Loop pages
                    /*foreach (var page in result.Pages)
                    {
                        Console.WriteLine($"\n===== PAGE {page.PageNumber} =====");

                        for (int i = 0; i < page.Lines.Count; i++)
                        {
                            DocumentLine line = page.Lines[i];
                            Console.WriteLine($"  Line {i} has content: '{line.Content}'.");
                        }

                        // Find tables belonging to this page
                        var tablesOnPage = result.Tables
                            .Where(t => t.BoundingRegions.Any(br => br.PageNumber == page.PageNumber));

                        foreach (var table in tablesOnPage)
                        {
                            Console.WriteLine($"\n--- Table (Rows: {table.RowCount}, Cols: {table.ColumnCount}) ---");

                            // Print table cells by rows & columns
                            for (int r = 0; r < table.RowCount; r++)
                            {
                                var rowValues = new List<string>();

                                for (int c = 0; c < table.ColumnCount; c++)
                                {
                                    var cell = table.Cells.FirstOrDefault(x => x.RowIndex == r && x.ColumnIndex == c);
                                    rowValues.Add(cell?.Content ?? "");
                                }

                                Console.WriteLine(string.Join(" | ", rowValues));
                            }
                        }
                    }*/

                    /*if (_persister != null)J
                    {
                        try
                        {
                            string json = JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = false });
                            await _persister.PersistAsync(operationId, modelId, json, pageCount, cancellationToken);
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex, "Failed to persist analyze result for op {OpId}", operationId);
                        }
                    }*/

                    //return result!;
                }
                catch (RequestFailedException rfe) /*when (IsTransient(rfe) && attempt <= _options.MaxRetries)*/
                {
                    _logger.LogError(rfe, "Analysis op {OpId} failed permanently", operationId);
                    /*var delay = BackoffDelay(attempt);
                    _logger.LogWarning(rfe, "Transient request failure - attempt {Attempt}/{MaxRetries}. Retrying after {Delay}s", attempt, _options.MaxRetries, delay.TotalSeconds);
                    ProgressChanged?.Invoke(new AnalyzeProgress(operationId, null, $"Retrying ({attempt})"));
                    await Task.Delay(delay, cancellationToken);*/
                }
                catch (Exception ex) when (attempt <= _options.MaxRetries)
                {
                    _logger.LogError(ex, "Analysis op {OpId} failed permanently", operationId);
                    /*var delay = BackoffDelay(attempt);
                    _logger.LogWarning(ex, "Unexpected error - attempt {Attempt}/{MaxRetries}. Retrying after {Delay}s", attempt, _options.MaxRetries, delay.TotalSeconds);
                    ProgressChanged?.Invoke(new AnalyzeProgress(operationId, null, $"Retrying ({attempt})"));
                    await Task.Delay(delay, cancellationToken);*/
                }
                catch (Exception finalEx)
                {
                    _logger.LogError(finalEx, "Analysis op {OpId} failed permanently", operationId);
                    throw;
                }
            }
        }
        private async void TrackUsage(string modelId, int pageCount, string operation, AnalyzeResult result)
        {
            // Never let usage tracking break document processing
            try
            {
                var aiCtx = _aiContext.Current;
                /*var appCtx = _appContext.Current;*/

                if (aiCtx == null || pageCount <= 0)
                    return;

                // Build usage context for calculator
                var cost = _costCalculator.Calculate(new DocumentIntelligenceUsageContext
                {
                    Sku = "S0", // or from options/config later
                    OperationType = IsPrebuiltModel(modelId) ? "Prebuilt" : "Read",
                    PagesInRequest = pageCount,
                    PagesUsedThisMonth = 0 // 🔑 replace later with monthly aggregation
                });

                var dto = new ProcessingUsageLogDto
                {
                    TenantId = aiCtx.TenantId!,
                    /*AppName = appCtx?.AppName ?? "UnknownApp",*/
                    EntityPublicId = aiCtx.EntityPublicId!,
                    ExecutionId = aiCtx.ExecutionId!,
                    CommandName = aiCtx.CommandName!,
                    CorrelationId = aiCtx.CorrelationId!,

                    Provider = "AzureDocumentIntelligence",
                    Operation = operation,
                    ModelOrService = modelId,

                    InputUnits = pageCount,
                    OutputUnits = 0,
                    CachedUnits = 0,

                    InputUnitsCostUsd = cost,

                    // Optional: store raw response
                    ResponsePayloadJson = JsonSerializer.Serialize(result)
                };

                await _usageTracker.TrackAsync(dto);

                await _tenantWalletService.DeductFundsAsync(
                aiCtx.TenantId!, cost, "Azure Doc Intel usage deduction");

                await _tenantBalanceService.DeductTokensAsync(aiCtx.TenantId!, pageCount);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Doc Intel usage tracking failed");
            }
        }
        private static bool IsPrebuiltModel(string modelId)
        {
            return modelId.StartsWith("prebuilt-", StringComparison.OrdinalIgnoreCase)
                || modelId.Equals("layout", StringComparison.OrdinalIgnoreCase)
                || modelId.Equals("invoice", StringComparison.OrdinalIgnoreCase);
        }
    }
}

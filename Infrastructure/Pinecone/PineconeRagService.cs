using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Azure.AI.OpenAI;
using Azure;
using CS.Base.Domain.DocumentAI.Models;
using System.Diagnostics;
using System.Collections.Concurrent;
using CS.Base.Interfaces.OpenAI;
using CS.Base.Domain.OpenAI;
using Microsoft.Graph.Models;
using CS.Base.Interfaces.Llm;
using CS.Base.Interfaces.Common;
using CS.Base.Domain.Billing.Interfaces;
using Microsoft.Graph.Models.Security;
using System.Net.Http.Json;

namespace CS.Infra.Pinecone
{
    public class PineconeRagService
    {
        private readonly HttpClient _httpClient;
        private readonly string _embeddingDeployment;
        private readonly string _pineconeApiKey;
        private readonly string _pineconeEnvironment;
        private readonly string _pineconeIndex;
        private readonly OpenAIClient _openAiClient;

        private const int MaxChunkTokens = 500;
        private const int MaxChunkChars = 1500;
        private const int OverlapSentences = 1;
        private const int TokenApproxPerWord = 1;

        private int embeddingTokens = 0;
        private double embeddingCost = 0.0;

        private readonly IProcessingUsageTracker _processingUsageTracker;
        protected readonly IAIExecutionContextAccessor _aiContext;

        private readonly ITenantBalanceService _tenantBalanceService;

        private readonly ITenantWalletService _tenantWalletService;
        public PineconeRagService(IAIExecutionContextAccessor aiContext, IProcessingUsageTracker processingUsageTracker, ITenantBalanceService tenantBalanceService, ITenantWalletService tenantWalletService)
        {
            _pineconeApiKey = "pcsk_63BS3z_QvSBqcbp4ioQDEMMgJgzXUBazCZSez1Myv4szjBSuiVYvxnjGqEydXQJtUCkgoj"/*"Pinecone:ApiKey"*/;
            _pineconeEnvironment = "us-east-1"/*"Pinecone:Environment"*/;
            _pineconeIndex = "legal-rag-index-1"/*"Pinecone:IndexName"*/;

            _httpClient = new HttpClient();
            _httpClient.BaseAddress = new Uri($"https://legal-rag-index-1-6ef1t4g.svc.aped-4627-b74a.pinecone.io");
            _httpClient.DefaultRequestHeaders.Add("Api-Key", _pineconeApiKey);

            _openAiClient = new OpenAIClient(new Uri("https://cag-openai-dev.openai.azure.com/"/*"AzureOpenAI:Endpoint"*/), new AzureKeyCredential("c3329eadcccd41158ae1ccb3c538eb53"/*"AzureOpenAI:Key"*/));
            _embeddingDeployment = "text-embedding-ada-002"/*"AzureOpenAI:EmbeddingDeployment"*/;

            _aiContext = aiContext;
            _processingUsageTracker = processingUsageTracker;

            _tenantBalanceService = tenantBalanceService;
            _tenantWalletService = tenantWalletService;
        }
        public async Task<List<RetrievedChunk>> QueryCaseDetailsAsync(string entityId, string[] caseExtractionQueries, int topKPerQuery = 5)
        {
            var allMatches = new List<RetrievedChunk>();

            foreach (var q in caseExtractionQueries)
            {
                var matches = await QueryPagesAsync(q, entityId, topKPerQuery);
                allMatches.AddRange(matches);
            }

            // dedupe by (FileName, PageNumber)
            return allMatches
                .GroupBy(c => (c.FileName, c.PageNumber))
                .Select(g => g.OrderByDescending(x => x.Score).First())
                .OrderByDescending(x => x.Score)
                .ToList();
        }
        public async Task UploadChunksAsync(string[] chunks, string documentId)
        {
            var vectors = new List<object>();


            foreach (var (chunk, i) in chunks.Select((text, idx) => (text, idx)))
            {
                var embedding = await GetEmbeddingAsync(chunk);
                vectors.Add(new
                {
                    /*id = Guid.NewGuid().ToString(),*/
                    id = GenerateDeterministicId(chunk), // 🔐 Same chunk → same ID
                    /* ✅ Why This Matters
                     * Prevents duplicate uploads for identical chunks 
                     * Lets you update embeddings later if needed (e.g., switch models) 
                     * Supports idempotent retries safely 
                     * So, This ensures idempotency in Pinecone vector uploads — 
                     * i.e., same chunk content always gets the same ID
                     */
                    values = embedding,
                    metadata = new
                    {
                        documentId = documentId.ToString(),
                        content = chunk
                    }
                });
            }

            var body = new { vectors = vectors, @namespace = "Default" };
            var content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync("/vectors/upsert", content);
            //response.EnsureSuccessStatusCode();
            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();
                Console.WriteLine($"[Pinecone Error] UploadChunksAsync failed: {response.StatusCode}\n{error}");
            }
            else
                response.EnsureSuccessStatusCode();
        }
        /*private void DrawProgressBar(double percent, int barSize = 40)
        {
            int filled = (int)(percent / 100 * barSize);
            string bar = new string('█', filled) + new string('░', barSize - filled);
            Console.Write($"\r[{bar}] {percent:0.0}%");
        }*/
        public async Task<int> ProbeEmbeddingDimensionAsync()
        {
            var emb = await GetEmbeddingSafeAsync_OLD("hello world", pageNumber: -1, maxRetries: 2);
            Console.WriteLine($"Embedding dimension from model {_embeddingDeployment} = {emb.Length}");
            return emb.Length;
        }        
        public async Task<List<string>> QueryAsync(string question, string documentId, int topK = 5)
        {
            var embedding = await GetEmbeddingAsync(question);

            var requestBody = new
            {
                vector = embedding,
                topK = topK,
                includeMetadata = true,
                filter = new { documentId = documentId.ToString() },
                @namespace = "Default"
            };

            var content = new StringContent(JsonSerializer.Serialize(requestBody), Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync("/query", content);
            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();
                Console.WriteLine($"[Pinecone Error] QueryAsync failed: {response.StatusCode}\n{error}");
            }
            response.EnsureSuccessStatusCode();

            var result = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(result);
            var matches = doc.RootElement.GetProperty("matches");

            var chunks = new List<string>();
            foreach (var match in matches.EnumerateArray())
            {
                var score = match.GetProperty("score").GetDouble();
                var chunk = match.GetProperty("metadata").GetProperty("content").GetString();
                Console.WriteLine($"[Match Score: {score:F3}] {chunk?.Substring(0, Math.Min(100, chunk.Length))}...");
                chunks.Add(chunk);
            }

            return chunks;
        }
        public async Task<List<RetrievedChunk>> QueryPagesAsync(string question, string? entityId = null, int topK = 10)
        {
            var queryEmbedding = await GetEmbeddingAsync(question);

            var requestBody = new
            {
                vector = queryEmbedding,
                topK = topK,
                includeMetadata = true,
                @namespace = "Default",
                filter = string.IsNullOrWhiteSpace(entityId)
                    ? null
                    : new { entityId = entityId }
            };

            var jsonContent = JsonSerializer.Serialize(requestBody, new JsonSerializerOptions { IgnoreNullValues = true });
            var content = new StringContent(jsonContent, Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync("/query", content);
            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();
                Console.WriteLine($"❌ [Pinecone Error] QueryAsync failed: {response.StatusCode}\n{error}");
                return new();
            }

            var json = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);

            if (!doc.RootElement.TryGetProperty("matches", out var matches)) return new();

            var allChunks = new List<RetrievedChunk>();

            foreach (var match in matches.EnumerateArray())
            {
                if (!match.TryGetProperty("metadata", out var metadata)) continue;

                // entity/file
                string claimId = metadata.TryGetProperty("entityId", out var cid) ? cid.GetString() ?? "" : "";
                string fileName = metadata.TryGetProperty("fileName", out var fn) ? fn.GetString() ?? "" : "";

                // pages: ["19","20","21"]
                int pageNumber = -1;
                if (metadata.TryGetProperty("pages", out var pgArr) && pgArr.ValueKind == JsonValueKind.Array)
                {
                    var numbers = pgArr.EnumerateArray()
                        .Select(e => e.GetString())
                        .Where(s => !string.IsNullOrWhiteSpace(s))
                        .Select(s => int.TryParse(s, out var n) ? (int?)n : null)
                        .Where(n => n.HasValue)
                        .Select(n => n!.Value)
                        .ToList();

                    if (numbers.Count > 0)
                        pageNumber = numbers.Min(); // or .First()
                }

                // content / preview
                string text =
                    metadata.TryGetProperty("content", out var txt) ? (txt.GetString() ?? "") :
                    metadata.TryGetProperty("preview", out var pv) ? (pv.GetString() ?? "") :
                    "";

                double score = match.TryGetProperty("score", out var s) ? s.GetDouble() : 0;

                var chunk = new RetrievedChunk
                {
                    ClaimId = claimId,
                    FileName = fileName,
                    PageNumber = pageNumber,
                    Text = text,
                    Score = score
                };

                allChunks.Add(chunk);
            }

            // ✅ Group by (FileName, PageNumber) and keep highest-score per group
            var grouped = allChunks
                .GroupBy(c => (c.FileName, c.PageNumber))
                .Select(g => g.OrderByDescending(x => x.Score).First())
                .ToList();

            return grouped;
        }
        public async Task<IReadOnlyList<float>> GetEmbeddingAsync(string text)
        {
            var result = await _openAiClient.GetEmbeddingsAsync(
                deploymentOrModelName: _embeddingDeployment,
                new EmbeddingsOptions(text));

            return result.Value.Data[0].Embedding;
        }

        private const int DefaultEmbeddingDimension = 1536; // set per your model

        public string[] ChunkDocument(string text)
        {
            var sentences = Regex.Split(text, @"(?<=[.!?])\s+");
            var chunks = new List<string>();
            var currentChunk = new List<string>();
            int currentTokenCount = 0;

            for (int i = 0; i < sentences.Length; i++)
            {
                string sentence = sentences[i];
                int sentenceTokens = EstimateTokenCount(sentence);

                if (currentTokenCount + sentenceTokens > MaxChunkTokens && currentChunk.Count > 0)
                {
                    chunks.Add(string.Join(" ", currentChunk));

                    // Retain overlap
                    currentChunk = currentChunk.Skip(Math.Max(0, currentChunk.Count - OverlapSentences)).ToList();
                    currentTokenCount = EstimateTokenCount(string.Join(" ", currentChunk));
                }

                currentChunk.Add(sentence);
                currentTokenCount += sentenceTokens;
            }

            if (currentChunk.Count > 0)
            {
                chunks.Add(string.Join(" ", currentChunk));
            }

            return chunks.ToArray();
        }
        public List<(string Chunk, int PageNumber)> ChunkDocumentWithPages(List<DocumentPage> pages)
        {
            var result = new List<(string, int)>();

            foreach (var page in pages)
            {
                var sentences = Regex.Split(page.Text, @"(?<=[.!?])\s+");
                var currentChunk = new List<string>();
                int currentLength = 0;

                for (int i = 0; i < sentences.Length; i++)
                {
                    string sentence = sentences[i];
                    int sentenceLength = sentence.Length;

                    if (currentLength + sentenceLength > MaxChunkChars && currentChunk.Count > 0)
                    {
                        result.Add((string.Join(" ", currentChunk), page.PageNumber));

                        // overlap
                        currentChunk = currentChunk
                            .Skip(Math.Max(0, currentChunk.Count - OverlapSentences))
                            .ToList();

                        currentLength = currentChunk.Sum(s => s.Length);
                    }

                    currentChunk.Add(sentence);
                    currentLength += sentenceLength;
                }

                if (currentChunk.Count > 0)
                {
                    result.Add((string.Join(" ", currentChunk), page.PageNumber));
                }
            }

            return result;
        } // USED
        /*public List<(string Chunk, int PageNumber)> ChunkDocumentWithPages(List<(string Text, int PageNumber)> pages)
        {
            var result = new List<(string, int)>();

            foreach (var (pageText, pageNum) in pages)
            {
                var sentences = Regex.Split(pageText, @"(?<=[.!?])\s+");
                var currentChunk = new List<string>();
                int currentTokenCount = 0;

                for (int i = 0; i < sentences.Length; i++)
                {
                    var sentence = sentences[i];
                    var tokenCount = EstimateTokenCount(sentence);

                    if (currentTokenCount + tokenCount > MaxChunkTokens && currentChunk.Count > 0)
                    {
                        result.Add((string.Join(" ", currentChunk), pageNum));

                        currentChunk = currentChunk.Skip(Math.Max(0, currentChunk.Count - OverlapSentences)).ToList();
                        currentTokenCount = EstimateTokenCount(string.Join(" ", currentChunk));
                    }

                    currentChunk.Add(sentence);
                    currentTokenCount += tokenCount;
                }

                if (currentChunk.Count > 0)
                {
                    result.Add((string.Join(" ", currentChunk), pageNum));
                }
            }

            return result;
        }*/
        private int EstimateTokenCount(string text)
        {
            return text.Split(new[] { ' ', '\t', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries).Length * TokenApproxPerWord;
        }
        public async Task<(bool IndexingDone, string IndexingMessage, int IndexingAttempts)> WaitForIndexReadinessAsync(string documentId, string testQuery, int topK = 1, int initialDelayMs = 10000, int maxDelayMs = 100000, int maxRetries = 5)
        {
            int retries = 0;
            int delayMs = initialDelayMs;

            while (retries < maxRetries)
            {
                retries++;

                var retrievedChunks = await QueryPagesAsync(testQuery, documentId, topK);

                if (retrievedChunks.Count > 0)
                {
                    var sample = string.Join("\n---\n", retrievedChunks.Select(c =>
                        $"📄 **{c.FileName}** (Claim: {c.ClaimId}, Page {c.PageNumber}, Score: {c.Score:F2})\n{c.Text[..Math.Min(c.Text.Length, 200)]}..."));

                    return (
                        IndexingDone: true,
                        IndexingMessage: $"✅ Index is ready. Sample chunk(s):\n{sample}",
                        IndexingAttempts: retries
                    );
                }

                Console.WriteLine($"⏳ Index not ready (attempt {retries}/{maxRetries}). Waiting {delayMs}ms...");
                await Task.Delay(delayMs);
                delayMs = Math.Min(delayMs * 2, maxDelayMs); // Exponential backoff
            }

            return (
                IndexingDone: false,
                IndexingMessage: "⚠️ Index did not become ready after maximum retries.",
                IndexingAttempts: retries
            );
        }
        private static string GenerateDeterministicId(string chunk)
        {
            using var sha = SHA256.Create();
            var hash = sha.ComputeHash(Encoding.UTF8.GetBytes(chunk));
            return Convert.ToHexString(hash); // e.g., "A4C1B2..." (uppercase hex string)
        }
        public async Task<List<int>> GetIndexedPagesAsync(string entityId)
        {
            float[] zeroVector = new float[1536];

            var requestBody = new
            {
                vector = zeroVector,
                topK = 10000,
                includeMetadata = true,
                @namespace = "Default",
                filter = new Dictionary<string, object>
                {
                    ["entityId"] = new Dictionary<string, object>
                    {
                        ["$eq"] = entityId
                    }
                }
            };

            var content = new StringContent(
                JsonSerializer.Serialize(requestBody),
                Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync("/query", content);
            var json = await response.Content.ReadAsStringAsync();

            using var doc = JsonDocument.Parse(json);
            var matches = doc.RootElement.GetProperty("matches");

            HashSet<int> pages = new();

            foreach (var m in matches.EnumerateArray())
            {
                if (m.TryGetProperty("metadata", out var md) &&
                    md.TryGetProperty("pageNumber", out var pnum) &&
                    pnum.TryGetInt32(out var p))
                {
                    pages.Add(p);
                }
            }

            return pages.ToList();
        }
        public async Task<int> GetIndexedChunkCountAsync(string entityId)
        {
            float[] zeroVector = new float[1536];

            var requestBody = new
            {
                vector = zeroVector,
                topK = 10000,
                includeMetadata = false,
                @namespace = "Default",
                filter = new Dictionary<string, object>
                {
                    ["entityId"] = new Dictionary<string, object>
                    {
                        ["$eq"] = entityId
                    }
                }
            };

            var json = JsonSerializer.Serialize(requestBody);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync("/query", content);
            var body = await response.Content.ReadAsStringAsync();

            using var doc = JsonDocument.Parse(body);
            var matches = doc.RootElement.GetProperty("matches");

            return matches.GetArrayLength();
        }

        // IMPORTANT: Expect chunks as List<(string Chunk, List<int> Pages, int TokenCount)>
        public async Task<UploadResult> UploadAllBatchesWithProgressAsync_OLD(List<(string Chunk, List<int> Pages, int TokenCount)> chunks, string entityId, string fileName, int batchSize = 200, int maxDegreeOfParallelism = 4, int maxRetriesPerBatch = 3, CancellationToken cancellationToken = default)
        {

            Console.WriteLine($"Indexing Document {fileName} of entity {entityId} into tenant {_aiContext.Current?.TenantId}");

            if (chunks is null) throw new ArgumentNullException(nameof(chunks));
            if (batchSize <= 0) throw new ArgumentOutOfRangeException(nameof(batchSize));
            if (maxDegreeOfParallelism <= 0) maxDegreeOfParallelism = 1;
            if (maxRetriesPerBatch < 0) maxRetriesPerBatch = 0;

            int totalChunks = chunks.Count;
            int totalBatches = (int)Math.Ceiling((double)totalChunks / batchSize);
            var stopwatch = Stopwatch.StartNew();

            // Build batches (each batch contains tuples with global chunk index)
            var indexedChunks = chunks.Select((c, idx) => (c.Chunk, c.Pages, c.TokenCount, ChunkIndex: idx)).ToList();
            var batches = Enumerable.Range(0, totalBatches)
                .Select(i => indexedChunks.Skip(i * batchSize).Take(batchSize).ToList())
                .ToList();

            var successfulBatches = new ConcurrentDictionary<int, bool>();
            var failedBatches = new ConcurrentDictionary<int, string>();
            int completedBatches = 0;

            object progressLock = new();
            void DrawProgress()
            {
                lock (progressLock)
                {
                    double percent = (double)completedBatches / totalBatches * 100.0;
                    DrawProgressBar(percent);
                    Console.WriteLine($"Batch progress: {completedBatches}/{totalBatches} ({percent:0.0}%)");
                }
            }

            // Thread-safe RNG instance for jitter
            var rng = new ThreadLocal<Random>(() => new Random(Guid.NewGuid().GetHashCode()));

            // Bounded parallel processing using semaphore
            using var sem = new SemaphoreSlim(maxDegreeOfParallelism);
            var uploadTasks = new List<Task>();

            for (int i = 0; i < totalBatches; i++)
            {
                await sem.WaitAsync(cancellationToken);

                int idx = i;
                var t = Task.Run(async () =>
                {
                    try
                    {
                        await UploadBatchWithRetryAsync(idx);
                    }
                    finally
                    {
                        sem.Release();
                    }
                }, cancellationToken);

                uploadTasks.Add(t);
            }
            // Upload single batch with retries
            async Task UploadBatchWithRetryAsync(int batchIndex)
            {
                var batch = batches[batchIndex];
                int attempt = 0;
                long baseBackoffMs = 500;
                Exception lastEx = null;

                while (attempt <= maxRetriesPerBatch && !cancellationToken.IsCancellationRequested)
                {
                    attempt++;
                    try
                    {
                        // Upload batch (this method computes embeddings for items and performs the HTTP upsert)
                        await UploadChunksWithPagesAsync_OLD(batch, entityId, fileName, cancellationToken);

                        successfulBatches[batchIndex] = true;
                        Interlocked.Increment(ref completedBatches);
                        DrawProgress();
                        //Console.WriteLine($"✅ Batch {batchIndex + 1}/{totalBatches} uploaded (attempt {attempt})");
                        return;
                    }
                    catch (Exception ex)
                    {
                        lastEx = ex;
                        Console.WriteLine($"⚠️ Batch {batchIndex + 1}/{totalBatches} failed on attempt {attempt}: {ex.Message}");

                        if (attempt > maxRetriesPerBatch)
                        {
                            failedBatches[batchIndex] = ex.Message;
                            Interlocked.Increment(ref completedBatches);
                            DrawProgress();
                            Console.WriteLine($"❌ Batch {batchIndex + 1}/{totalBatches} permanently failed after {attempt - 1} retries.");
                            return;
                        }

                        // Exponential backoff with jitter
                        var jitter = rng.Value.Next(100, 400);
                        var delayMs = (int)(Math.Pow(2, attempt - 1) * baseBackoffMs) + jitter;
                        Console.WriteLine($"   ↻ Retrying batch {batchIndex + 1} in {delayMs}ms (attempt {attempt}/{maxRetriesPerBatch})...");
                        try
                        {
                            await Task.Delay(delayMs, cancellationToken);
                        }
                        catch (TaskCanceledException) { break; }
                    }
                }

                if (cancellationToken.IsCancellationRequested && !successfulBatches.ContainsKey(batchIndex))
                {
                    failedBatches[batchIndex] = "cancelled";
                }
            }
            
            // Wait for all tasks to finish
            await Task.WhenAll(uploadTasks);

            // Sequential reattempt of failed batches (stronger retry policy)
            var failedIndices = failedBatches.Keys.OrderBy(x => x).ToList();
            if (failedIndices.Any() && !cancellationToken.IsCancellationRequested)
            {
                Console.WriteLine();
                Console.WriteLine($"🔁 Starting sequential reattempt of {failedIndices.Count} failed batches...");

                int reattemptRetries = Math.Max(2, maxRetriesPerBatch);
                long reattemptBackoffBaseMs = 1000;

                var permanentlyFailed = new List<int>();

                foreach (var idx in failedIndices)
                {
                    if (cancellationToken.IsCancellationRequested) break;

                    bool reuploaded = false;
                    Exception lastException = null;

                    for (int attempt = 1; attempt <= reattemptRetries && !cancellationToken.IsCancellationRequested; attempt++)
                    {
                        try
                        {
                            Console.WriteLine($"   ↻ Reattempting batch {idx + 1}/{totalBatches} (attempt {attempt}/{reattemptRetries})...");
                            await UploadChunksWithPagesAsync_OLD(batches[idx], entityId, fileName, cancellationToken);
                            reuploaded = true;
                            Console.WriteLine($"   ✅ Reattempt succeeded for batch {idx + 1}");
                            break;
                        }
                        catch (Exception ex)
                        {
                            lastException = ex;
                            var jitter = rng.Value.Next(200, 800);
                            var delayMs = (int)(Math.Pow(2, attempt - 1) * reattemptBackoffBaseMs) + jitter;
                            Console.WriteLine($"      ↻ Reattempt failed: {ex.Message}. Waiting {delayMs}ms");
                            try
                            {
                                await Task.Delay(delayMs, cancellationToken);
                            }
                            catch (TaskCanceledException) { break; }
                        }
                    }

                    if (!reuploaded)
                    {
                        permanentlyFailed.Add(idx);
                        failedBatches[idx] = lastException?.Message ?? "unknown";
                        Console.WriteLine($"   ❌ Permanently failed batch {idx + 1}");
                    }
                    else
                    {
                        failedBatches.TryRemove(idx, out _);
                        successfulBatches[idx] = true;
                    }
                }

                failedIndices = permanentlyFailed;
            }

            stopwatch.Stop();

            var result = new UploadResult
            {
                TotalChunks = totalChunks,
                TotalBatches = totalBatches,
                SuccessfulBatches = successfulBatches.Count,
                FailedBatches = failedBatches.Count,
                FailedBatchIndices = failedBatches.Keys.OrderBy(x => x).ToList(),
                Elapsed = stopwatch.Elapsed
            };

            Console.WriteLine($"Total {embeddingTokens} Embeddings generated at {embeddingCost}");

            await _processingUsageTracker.TrackAsync(
                        new Base.Domain.Common.ProcessingUsageLogDto
                        {
                            TenantId = _aiContext.Current?.TenantId,
                            AppName = "",
                            EntityPublicId = _aiContext.Current?.EntityPublicId,
                            ExecutionId = _aiContext.Current?.ExecutionId,
                            CommandName = _aiContext.Current?.CommandName,
                            Provider = "ada",
                            Operation = _aiContext.Current?.CommandName,
                            ModelOrService = "ada",
                            InputUnits = embeddingTokens,
                            CachedUnits = 0,
                            OutputUnits = 0,
                            InputUnitsCostUsd = embeddingCost,
                            CachedUnitsCostUsd = 0.0,
                            OutputUnitsCostUsd = 0.0,
                            RequestPayloadJson = null,
                            ResponsePayloadJson = null
                        });

            await _tenantWalletService.DeductFundsAsync(
                _aiContext.Current?.TenantId, embeddingCost, "OpenAI Embeddings usage deduction");

            await _tenantBalanceService.DeductTokensAsync(_aiContext.Current?.TenantId, embeddingTokens);

            Console.WriteLine();
            Console.WriteLine($"🎉 Upload finished in {result.Elapsed:hh\\:mm\\:ss}. Success: {result.SuccessfulBatches}, Failed: {result.FailedBatches}");

            if (result.FailedBatches > 0)
            {
                Console.WriteLine("Failed batch indices: " + string.Join(",", result.FailedBatchIndices.Select(i => (i + 1).ToString())));
            }

            return result;
        }

        // Small helper: draw a simple console progress bar (keeps original style)
        private void DrawProgressBar(double percent)
        {
            const int totalBlocks = 40;
            int filled = (int)Math.Round((percent / 100.0) * totalBlocks);
            filled = Math.Min(totalBlocks, Math.Max(0, filled));
            var bar = new string('█', filled).PadRight(totalBlocks, ' ');
            Console.Write($"\r[{bar}] {percent:0.0}%   ");
            if (percent >= 100.0) Console.WriteLine();
        } // USED
        
        // UploadChunksWithPagesAsync: computes embeddings for the given batch, builds deterministic IDs, and upserts to Pinecone.
        // batch: List of (Chunk, Pages, TokenCount, ChunkIndex)
        public async Task UploadChunksWithPagesAsync_OLD( /* USED */
            List<(string Chunk, List<int> Pages, int TokenCount, int ChunkIndex)> batch, string entityId, string fileName, CancellationToken cancellationToken = default)
        {
            if (batch == null || batch.Count == 0) return;

            int firstPage = batch.Select(b => b.Pages.First()).Min();
            int lastPage = batch.Select(b => b.Pages.Last()).Max();

            // Build vectors list
            var vectors = new List<object>(batch.Count);

            foreach (var item in batch)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var chunkText = item.Chunk;
                var pageSpan = item.Pages;
                var tokens = item.TokenCount;
                var chunkIndex = item.ChunkIndex;

                // Compute embedding (your existing safe wrapper). Keep it per-chunk to avoid OOM.
                var embedding = await GetEmbeddingSafeAsync_OLD(chunkText, pageSpan.First()); // adapt GetEmbeddingSafeAsync signature if needed

                if (embedding == null)
                {
                    Console.WriteLine($"❌ NULL embedding for chunk index {chunkIndex} (pages {string.Join(",", pageSpan)})");
                    // Depending on policy, skip or include empty vector. We'll throw to let caller retry.
                    throw new InvalidOperationException($"Embedding generation returned null for chunk {chunkIndex}");
                }

                // Validate embedding length (ada-002 => 1536). If you migrate to embedding-3-large change this check.
                if (embedding.Length != 1536)
                {
                    Console.WriteLine($"❌ BAD embedding length ({embedding.Length}) for chunk index {chunkIndex}");
                    // You may choose to continue or throw; throwing causes the retry logic upstream to handle it.
                    throw new InvalidOperationException($"Embedding length {embedding.Length} unexpected for chunk {chunkIndex}");
                }

                // Deterministic ID: entity_file_chunkIndex_hash
                string safeFile = Path.GetFileNameWithoutExtension(fileName)
                                     .Replace(" ", "_")
                                     .Replace("/", "_")
                                     .Replace("\\", "_");

                string chunkHash = ComputeShortSha256Hex_OLD(chunkText); // 12-16 hex chars
                string deterministicId = $"{entityId}_{safeFile}_{chunkIndex}_{chunkHash}";

                // metadata
                var metadata = new
                {
                    entityId = entityId,
                    fileName = fileName,
                    pages = pageSpan.Select(p => p.ToString()).ToArray(), // <- string array
                    tokens = tokens,
                    content = chunkText,
                    preview = chunkText.Length <= 200 ? chunkText : chunkText.Substring(0, 200)
                };

                vectors.Add(new
                {
                    id = deterministicId,
                    values = embedding,
                    metadata = metadata
                });
            }

            // Upsert to Pinecone via your HTTP client (adjust endpoint/path if needed)
            var body = new
            {
                vectors = vectors,
                @namespace = "Default"
            };

            var json = JsonSerializer.Serialize(body);
            using var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync("/vectors/upsert", content, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync(cancellationToken);
                Console.WriteLine($"❌ [Pinecone Error] UploadChunksWithPagesAsync failed: {response.StatusCode}\n{error}");
                // bubble up as exception to trigger retry
                throw new InvalidOperationException($"Pinecone upsert failed: {response.StatusCode} - {error}");
            }
            else
            {
                // success
                // Console.WriteLine($"✅ Upserted {vectors.Count} vectors (pages {firstPage}-{lastPage})");
            }
        }
        public async Task<float[]> GetEmbeddingSafeAsync_OLD(/* USED */
            string text, int pageNumber = -1, int expectedDimension = DefaultEmbeddingDimension, int maxRetries = 4, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(text))
                throw new ArgumentException("text is empty", nameof(text));

            int attempt = 0;
            var rng = new Random();

            while (true)
            {
                attempt++;

                try
                {
                    // Call into existing client
                    var response = await _openAiClient.GetEmbeddingsAsync(
                        deploymentOrModelName: _embeddingDeployment,
                        new EmbeddingsOptions(text),
                        cancellationToken: cancellationToken);

                    int promptTokens = (int)response?.Value?.Usage?.PromptTokens;
                    double cost = promptTokens * 0.00011 / 1000;

                    embeddingTokens = embeddingTokens + promptTokens;
                    embeddingCost = embeddingCost + cost;

                    // defensive navigation
                    var emb = response?.Value?.Data?.FirstOrDefault()?.Embedding;
                    if (emb == null)
                        throw new InvalidOperationException("Embedding result was null.");

                    // Convert to float[] if necessary (some SDKs give IReadOnlyList<float>)
                    var arr = emb is float[] fa ? fa : emb.ToArray();

                    if (arr.Length != expectedDimension)
                    {
                        throw new InvalidOperationException(
                            $"Embedding dimension mismatch. Expected {expectedDimension}, got {arr.Length}.");
                    }

                    return arr;
                }
                catch (Exception ex) when (attempt <= maxRetries && !cancellationToken.IsCancellationRequested)
                {
                    // Log and backoff, then retry
                    var backoffMs = (int)(Math.Pow(2, attempt - 1) * 300) + rng.Next(100, 400);
                    Console.WriteLine($"⚠️ Embedding attempt {attempt} failed for page {pageNumber}: {ex.Message}. Retrying in {backoffMs}ms...");
                    await Task.Delay(backoffMs, cancellationToken).ContinueWith(_ => { });
                    continue;
                }
                catch (Exception finalEx)
                {
                    // final failure — bubble up with context
                    var pageInfo = pageNumber > 0 ? $" page {pageNumber}" : string.Empty;
                    throw new Exception($"Failed to get valid embedding{pageInfo} after {attempt} attempts: {finalEx.Message}", finalEx);
                }
            }
        }
        private static string ComputeShortSha256Hex_OLD(string text, int length = 12)
        {
            if (string.IsNullOrEmpty(text)) return "empty";
            using var sha = SHA256.Create();
            var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(text));
            var hex = BitConverter.ToString(bytes).Replace("-", "").ToLowerInvariant();
            return hex.Substring(0, Math.Min(length, hex.Length));
        }

        /* NEW Code for Indexing, powered by Gemini */

        // Helper object for thread-safe cost accumulation
        private readonly object _costLock = new();

        public async Task<UploadResult> UploadAllBatchesWithProgressAsync(
            List<(string Chunk, List<int> Pages, int TokenCount)> chunks,
            string entityId,
            string fileName,
            int batchSize = 200,
            int maxDegreeOfParallelism = 4,
            int maxRetriesPerBatch = 3,
            CancellationToken cancellationToken = default)
        {
            Console.WriteLine($"Indexing Document {fileName} of entity {entityId} into tenant {_aiContext.Current?.TenantId}");

            if (chunks is null) throw new ArgumentNullException(nameof(chunks));
            if (batchSize <= 0) throw new ArgumentOutOfRangeException(nameof(batchSize));

            int totalChunks = chunks.Count;

            // Local thread-safe counters (prevents race conditions on class-level fields)
            long totalTokensGenerated = 0;
            double totalCostIncurred = 0.0;
            int completedBatches = 0;

            // Prepare Batches
            // We add the original index (ChunkIndex) here to ensure deterministic IDs later
            var indexedChunks = chunks.Select((c, idx) => (c.Chunk, c.Pages, c.TokenCount, ChunkIndex: idx)).ToList();
            var batches = indexedChunks
                .Select((x, i) => new { Index = i, Value = x })
                .GroupBy(x => x.Index / batchSize)
                .Select(g => g.Select(x => x.Value).ToList())
                .ToList();

            int totalBatches = batches.Count;
            var successfulBatches = new ConcurrentDictionary<int, bool>();
            var failedBatches = new ConcurrentDictionary<int, string>();

            var stopwatch = Stopwatch.StartNew();

            // Progress Reporting Helper
            void ReportProgress()
            {
                int current = Interlocked.Increment(ref completedBatches);
                double percent = (double)current / totalBatches * 100.0;

                // Log every 5 batches or on the last one to reduce console spam
                if (current % 5 == 0 || current == totalBatches)
                {
                    Console.WriteLine($"Batch progress: {current}/{totalBatches} ({percent:0.0}%)");
                }
            }

            // 1. Parallel Processing Loop
            var parallelOptions = new ParallelOptions
            {
                MaxDegreeOfParallelism = maxDegreeOfParallelism,
                CancellationToken = cancellationToken
            };

            await Parallel.ForEachAsync(Enumerable.Range(0, totalBatches), parallelOptions, async (batchIndex, ct) =>
            {
                var batch = batches[batchIndex];
                try
                {
                    // Internal retry logic for the batch
                    var (tokens, cost) = await UploadBatchWithRetryPolicyAsync(
                        batch, batchIndex, entityId, fileName, maxRetriesPerBatch, ct);

                    // Accumulate billing stats safely
                    Interlocked.Add(ref totalTokensGenerated, tokens);
                    lock (_costLock) { totalCostIncurred += cost; }

                    successfulBatches.TryAdd(batchIndex, true);
                    ReportProgress();
                }
                catch (Exception ex)
                {
                    failedBatches.TryAdd(batchIndex, ex.Message);
                    ReportProgress(); // Increment progress even on failure so the bar finishes
                    Console.WriteLine($"❌ Batch {batchIndex + 1}/{totalBatches} failed permanently: {ex.Message}");
                }
            });

            // 2. Sequential Recovery (Reattempt failed batches)
            if (!failedBatches.IsEmpty && !cancellationToken.IsCancellationRequested)
            {
                Console.WriteLine($"\n🔁 Starting sequential reattempt of {failedBatches.Count} failed batches...");

                var failedIndices = failedBatches.Keys.OrderBy(k => k).ToList();
                foreach (var idx in failedIndices)
                {
                    if (cancellationToken.IsCancellationRequested) break;

                    try
                    {
                        Console.WriteLine($"   ↻ Reattempting batch {idx + 1}...");
                        // 2 extra retries for recovery
                        var (tokens, cost) = await UploadBatchWithRetryPolicyAsync(
                            batches[idx], idx, entityId, fileName, 2, cancellationToken);

                        Interlocked.Add(ref totalTokensGenerated, tokens);
                        lock (_costLock) { totalCostIncurred += cost; }

                        failedBatches.TryRemove(idx, out _);
                        successfulBatches.TryAdd(idx, true);
                        Console.WriteLine($"   ✅ Batch {idx + 1} recovered.");
                    }
                    catch (Exception ex)
                    {
                        failedBatches[idx] = ex.Message; // Update error message
                        Console.WriteLine($"   ❌ Batch {idx + 1} failed recovery: {ex.Message}");
                    }
                }
            }

            stopwatch.Stop();

            // Update global class fields if strictly necessary, otherwise just use locals
            // (Assuming embeddingTokens/embeddingCost are class members you want updated)
            // embeddingTokens += totalTokensGenerated; 
            // embeddingCost += totalCostIncurred;

            var result = new UploadResult
            {
                TotalChunks = totalChunks,
                TotalBatches = totalBatches,
                SuccessfulBatches = successfulBatches.Count,
                FailedBatches = failedBatches.Count,
                FailedBatchIndices = failedBatches.Keys.OrderBy(x => x).ToList(),
                Elapsed = stopwatch.Elapsed
            };

            Console.WriteLine($"Total {totalTokensGenerated} Embeddings generated at ${totalCostIncurred:F5}");

            // Usage Tracking
            await _processingUsageTracker.TrackAsync(
                new Base.Domain.Common.ProcessingUsageLogDto
                {
                    TenantId = _aiContext.Current?.TenantId,
                    AppName = "",
                    EntityPublicId = _aiContext.Current?.EntityPublicId,
                    ExecutionId = _aiContext.Current?.ExecutionId,
                    CommandName = _aiContext.Current?.CommandName,
                    Provider = "ada",
                    Operation = _aiContext.Current?.CommandName,
                    ModelOrService = "ada",
                    InputUnits = (int)totalTokensGenerated,
                    CachedUnits = 0,
                    OutputUnits = 0,
                    InputUnitsCostUsd = totalCostIncurred,
                    CachedUnitsCostUsd = 0.0,
                    OutputUnitsCostUsd = 0.0,
                    RequestPayloadJson = null,
                    ResponsePayloadJson = null
                });

            await _tenantWalletService.DeductFundsAsync(
                _aiContext.Current?.TenantId, totalCostIncurred, "OpenAI Embeddings usage deduction");

            await _tenantBalanceService.DeductTokensAsync(_aiContext.Current?.TenantId, (int)totalTokensGenerated);

            Console.WriteLine($"\n🎉 Upload finished in {result.Elapsed:hh\\:mm\\:ss}. Success: {result.SuccessfulBatches}, Failed: {result.FailedBatches}");

            if (result.FailedBatches > 0)
            {
                Console.WriteLine("Failed batch indices: " + string.Join(",", result.FailedBatchIndices.Select(i => (i + 1).ToString())));
            }

            return result;
        }

        // Orchestrates retries for a specific batch
        private async Task<(int tokens, double cost)> UploadBatchWithRetryPolicyAsync(
            List<(string Chunk, List<int> Pages, int TokenCount, int ChunkIndex)> batch,
            int batchIndex,
            string entityId,
            string fileName,
            int maxRetries,
            CancellationToken ct)
        {
            int attempt = 0;
            var rng = new Random(); // Local instance is fine inside async method

            while (true)
            {
                attempt++;
                try
                {
                    return await UploadChunksWithPagesAsync(batch, entityId, fileName, ct);
                }
                catch (Exception ex)
                {
                    if (attempt > maxRetries || ct.IsCancellationRequested) throw;

                    // Exponential Backoff + Jitter
                    int delayMs = (int)(Math.Pow(2, attempt) * 500) + rng.Next(100, 500);
                    Console.WriteLine($"⚠️ Batch {batchIndex + 1} retry {attempt}/{maxRetries} in {delayMs}ms: {ex.Message}");

                    await Task.Delay(delayMs, ct);
                }
            }
        }

        public async Task<(int totalTokens, double totalCost)> UploadChunksWithPagesAsync(
            List<(string Chunk, List<int> Pages, int TokenCount, int ChunkIndex)> batch,
            string entityId,
            string fileName,
            CancellationToken cancellationToken = default)
        {
            if (batch == null || batch.Count == 0) return (0, 0.0);

            // 1. Get Batch Embeddings
            // This calls OpenAI once for the whole list instead of 200 times
            var texts = batch.Select(b => b.Chunk).ToList();
            var (embeddingsList, batchTokens, batchCost) = await GetEmbeddingsBatchSafeAsync(texts, cancellationToken: cancellationToken);

            if (embeddingsList.Count != batch.Count)
                throw new InvalidOperationException($"Embedding count mismatch. Sent {batch.Count}, got {embeddingsList.Count}");

            // 2. Build Pinecone Vectors
            var vectors = new List<object>(batch.Count);

            for (int i = 0; i < batch.Count; i++)
            {
                var item = batch[i];
                var vectorData = embeddingsList[i];

                string chunkHash = ComputeShortSha256Hex(item.Chunk);

                // Sanitize filename for ID
                string safeFile = Path.GetFileNameWithoutExtension(fileName)
                                     .Replace(" ", "_")
                                     .Replace("/", "_")
                                     .Replace("\\", "_");

                string deterministicId = $"{entityId}_{safeFile}_{item.ChunkIndex}_{chunkHash}";

                vectors.Add(new
                {
                    id = deterministicId,
                    values = vectorData,
                    metadata = new
                    {
                        entityId = entityId,
                        fileName = fileName,
                        pages = item.Pages.Select(p => p.ToString()).ToArray(),
                        tokens = item.TokenCount,
                        content = item.Chunk,
                        preview = item.Chunk.Length <= 200 ? item.Chunk : item.Chunk.Substring(0, 200)
                    }
                });
            }

            // 3. Upsert to Pinecone
            var payload = new
            {
                vectors = vectors,
                @namespace = "Default"
            };

            // Use JsonContent for memory efficiency (requires System.Net.Http.Json)
            // If not available, fall back to StringContent/JsonSerializer logic
            using var content = JsonContent.Create(payload);

            var response = await _httpClient.PostAsync("/vectors/upsert", content, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync(cancellationToken);
                throw new InvalidOperationException($"Pinecone upsert failed: {response.StatusCode} - {error}");
            }

            return (batchTokens, batchCost);
        }

        // Replaces GetEmbeddingSafeAsync (Single) with Batch version
        public async Task<(List<float[]> Embeddings, int Tokens, double Cost)> GetEmbeddingsBatchSafeAsync(
            List<string> texts,
            int expectedDimension = 1536,
            int maxRetries = 4,
            CancellationToken cancellationToken = default)
        {
            if (texts == null || !texts.Any())
                return (new List<float[]>(), 0, 0.0);

            int attempt = 0;
            var rng = new Random();

            while (true)
            {
                attempt++;
                try
                {
                    // Send entire batch in one request
                    var response = await _openAiClient.GetEmbeddingsAsync(
                        deploymentOrModelName: _embeddingDeployment,
                        new EmbeddingsOptions(texts), // Ensure your SDK supports List<string> constructor here
                        cancellationToken: cancellationToken);

                    // Usage calculation
                    int promptTokens = (int)(response?.Value?.Usage?.PromptTokens ?? 0);
                    double cost = promptTokens * 0.00011 / 1000;

                    // Mapping results
                    var dataItems = response?.Value?.Data;
                    if (dataItems == null) throw new InvalidOperationException("OpenAI returned null data.");

                    // OpenAI guarantees order matches input index, but sorting ensures safety
                    var sortedEmbeddings = dataItems
                        .OrderBy(x => x.Index)
                        .Select(x =>
                        {
                            var arr = x.Embedding.ToArray(); // or x.Embedding if it is already float[]
                            if (arr.Length != expectedDimension)
                                throw new InvalidOperationException($"Dimension mismatch: {arr.Length}");
                            return arr;
                        })
                        .ToList();

                    return (sortedEmbeddings, promptTokens, cost);
                }
                catch (Exception ex) when (attempt <= maxRetries && !cancellationToken.IsCancellationRequested)
                {
                    var backoffMs = (int)(Math.Pow(2, attempt - 1) * 300) + rng.Next(100, 400);
                    Console.WriteLine($"⚠️ Batch Embedding attempt {attempt} failed: {ex.Message}. Retrying in {backoffMs}ms...");
                    await Task.Delay(backoffMs, cancellationToken);
                }
                catch (Exception finalEx)
                {
                    throw new Exception($"Failed to get batch embeddings after {attempt} attempts: {finalEx.Message}", finalEx);
                }
            }
        }

        private static string ComputeShortSha256Hex(string text, int length = 12)
        {
            if (string.IsNullOrEmpty(text)) return "empty";
            using var sha = SHA256.Create();
            var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(text));
            var hex = BitConverter.ToString(bytes).Replace("-", "").ToLowerInvariant();
            return hex.Substring(0, Math.Min(length, hex.Length));
        }
    }
    public class UploadResult
    {
        public int TotalChunks { get; init; }
        public int TotalBatches { get; init; }
        public int SuccessfulBatches { get; init; }
        public int FailedBatches { get; init; }
        public List<int> FailedBatchIndices { get; init; } = new();
        public TimeSpan Elapsed { get; init; }
    }
}
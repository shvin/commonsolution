using CS.Base.Domain.DocumentIndexing;
using CS.Base.Interfaces.DocumentIndexing;
using CS.Infra.Pinecone;
using CS.Services.DocumentChunking;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.DocumentIndexing.Strategy
{
    public class PineconeIndexingStrategy : IIndexingStrategy
    {
        private readonly PineconeRagService _pineconeRagService;

        public PineconeIndexingStrategy(PineconeRagService pineconeRagService)
        {
            _pineconeRagService = pineconeRagService;
        }

        public async Task<IndexResult> IndexAsync(IndexDocumentRequest request, CancellationToken token = default)
        {
            Console.WriteLine($"Using Pinecone to index {request.DocumentPages.Count} pages...");
            try
            {
                Console.WriteLine($"Chunking {request.DocumentPages.Count} pages...");

                var chunksWithPages = _pineconeRagService.ChunkDocumentWithPages(request.DocumentPages);

                using var tokenizerAdapter = new MlNetTokenizerAdapter("text-embedding-ada-002");

                var chunker = new Chunker(tokenizerAdapter, maxTokens: 500, overlapTokens: 120);
                var chunks = chunker.ChunkDocument(request.DocumentPages);

                Console.WriteLine($"Total {chunksWithPages.Count} chunks...");

                // Split into small safe batches (e.g., 5 vectors per batch)
                int batchSize = 5;
                var batches = ChunkList(chunksWithPages, batchSize);

                Console.WriteLine($"{chunksWithPages.Count} chunks grouped into {batches.Count} batches...");

                //await _pineconeRagService.UploadChunksWithPagesAsync(chunksWithPages, request.EntityId, request.FileName);

                var sw = Stopwatch.StartNew();

                var result = await _pineconeRagService.UploadAllBatchesWithProgressAsync(
                    chunks: chunks, entityId: request.EntityId, 
                    fileName: request.FileName, 
                    batchSize: 5, maxDegreeOfParallelism: 4, maxRetriesPerBatch: 3, 
                    cancellationToken: CancellationToken.None);

                sw.Stop();
                Console.WriteLine($"UploadAllBatchesWithProgressAsync took {sw.ElapsedMilliseconds} ms");

                if (result.FailedBatches > 0)
                {
                    Console.WriteLine("Some batches still failed. Consider re-running or logging the failed batch details for manual review.");
                }


                return new IndexResult
                {
                    Success = true,
                    Provider = "pinecone",
                    ExternalId = ""
                };
            }
            catch (Exception ex)
            {
                return new IndexResult
                {
                    Success = false,
                    Provider = "pinecone",
                    ErrorMessage = ex.Message
                };
            }
        }
        public static List<List<T>> ChunkList<T>(List<T> source, int batchSize)
        {
            var result = new List<List<T>>();
            for (int i = 0; i < source.Count; i += batchSize)
            {
                result.Add(source.GetRange(i, Math.Min(batchSize, source.Count - i)));
            }
            return result;
        }
    }
}

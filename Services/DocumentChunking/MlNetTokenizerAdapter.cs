using CS.Base.Interfaces.Chunking;
using Microsoft.ML.Tokenizers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.DocumentChunking
{
    public class MlNetTokenizerAdapter : ITokenizer, IDisposable
    {
        private readonly Tokenizer _tokenizer; // Microsoft.ML.Tokenizers.Tokenizer
        private bool _disposed;

        /// <summary>
        /// modelOrEncoding: "text-embedding-ada-002" (recommended) or "cl100k_base" or "gpt-4o"
        /// </summary>
        public MlNetTokenizerAdapter(string modelOrEncoding = "text-embedding-ada-002")
        {
            // Try CreateForModel first (maps model -> encoding). Fallback to Create if needed.
            try
            {
                _tokenizer = TiktokenTokenizer.CreateForModel(modelOrEncoding);
            }
            catch (Exception)
            {
                // fall back to creating by encoding name if supported by package version
                //_tokenizer = TiktokenTokenizer.Create(modelOrEncoding);
            }
        }

        public int CountTokens(string text)
        {
            if (string.IsNullOrEmpty(text)) return 0;
            return _tokenizer.CountTokens(text);
            // alternatively: return _tokenizer.Encode(text).Count;
        }

        /// <summary>
        /// Returns the string index (character offset) corresponding to the first N tokens from the start.
        /// Uses Microsoft API: GetIndexByTokenCount
        /// </summary>
        public int GetIndexByTokenCount(string text, int tokenCount, out string processedText)
        {
            return _tokenizer.GetIndexByTokenCount(text, tokenCount, out processedText, out _);
        }

        /// <summary>
        /// Returns the string index corresponding to the last N tokens (from the end).
        /// </summary>
        public int GetIndexByTokenCountFromEnd(string text, int tokenCount, out string processedText)
        {
            return _tokenizer.GetIndexByTokenCountFromEnd(text, tokenCount, out processedText, out _);
        }

        public void Dispose()
        {
            if (!_disposed)
            {
                (_tokenizer as IDisposable)?.Dispose();
                _disposed = true;
            }
        }
    }
}

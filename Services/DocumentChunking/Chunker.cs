using CS.Base.Domain.DocumentAI.Models;
using CS.Base.Interfaces.Chunking;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace CS.Services.DocumentChunking
{
    public class Chunker
    {
        private readonly int MaxTokens;
        private readonly int OverlapTokens;
        private readonly ITokenizer Tokenizer;

        // Regexes
        private static readonly Regex SplitPattern =
            new Regex(@"(?<=[\.!\?])\s+|\n{2,}", RegexOptions.Compiled);

        private static readonly Regex AbbreviationTail =
            new Regex(@"(\b\w+)\.$", RegexOptions.Compiled);

        private static readonly Regex MultiSpace =
            new Regex(@"[ \u00A0]{2,}", RegexOptions.Compiled);

        private static readonly Regex MultiNewline =
            new Regex(@"\n{3,}", RegexOptions.Compiled);

        private static readonly HashSet<string> Abbreviations =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
        "Mr","Mrs","Ms","Dr","Prof","Rev","Hon",
        "vs","v","St","No","Pvt","Ltd","Inc","Corp","Sec","Fig","Assn"
        };

        public Chunker(ITokenizer tokenizer = null, int maxTokens = 500, int overlapTokens = 120)
        {
            Tokenizer = tokenizer ?? new MlNetTokenizerAdapter("text-embedding-ada-002");
            MaxTokens = maxTokens;
            OverlapTokens = overlapTokens;
        }

        public List<(string Chunk, List<int> Pages, int TokenCount)> ChunkDocument(List<DocumentPage> pages)
        {
            // 1. Pre-process pages
            var merged = pages
                .OrderBy(p => p.PageNumber)
                .Select(p => (Text: NormalizeWhitespace(p.Text), Page: p.PageNumber))
                .ToList();

            var sentenceList = new List<(string Sentence, int Page)>();

            // 2. Sentence splitting with abbreviation merging
            foreach (var (text, page) in merged)
            {
                if (string.IsNullOrWhiteSpace(text)) continue;

                var parts = SplitPattern.Split(text);

                for (int i = 0; i < parts.Length; i++)
                {
                    string s = parts[i].Trim();
                    if (string.IsNullOrWhiteSpace(s)) continue;

                    int merges = 0;

                    while (EndsWithAbbreviation(s) && i + 1 < parts.Length && merges < 3)
                    {
                        string next = parts[i + 1].Trim();
                        if (!string.IsNullOrWhiteSpace(next))
                        {
                            s += " " + next;
                        }
                        i++;
                        merges++;
                    }

                    sentenceList.Add((s, page));
                }
            }

            // 3. Token-aware safe splitting of oversized sentences
            var sentencesWithTokens = new List<(string Sentence, int Page, int Tokens)>();

            foreach (var (sent, page) in sentenceList)
            {
                int sentTokens = Tokenizer.CountTokens(sent);

                if (sentTokens <= MaxTokens)
                {
                    sentencesWithTokens.Add((sent, page, sentTokens));
                }
                else
                {
                    // Token-accurate slicing using tokenizer.GetIndexByTokenCount
                    string remaining = sent;

                    while (!string.IsNullOrWhiteSpace(remaining))
                    {
                        try
                        {
                            int idx = Tokenizer.GetIndexByTokenCount(remaining, MaxTokens, out string processed);

                            if (idx <= 0 || idx > remaining.Length)
                                idx = remaining.Length;

                            string part = remaining.Substring(0, idx).Trim();
                            int partTokens = Tokenizer.CountTokens(part);

                            sentencesWithTokens.Add((part, page, partTokens));

                            remaining = (idx < remaining.Length)
                                ? remaining.Substring(idx).TrimStart()
                                : string.Empty;
                        }
                        catch
                        {
                            // Fallback: avoid infinite loops
                            int idx = Math.Min(remaining.Length, MaxTokens * 4);
                            string part = remaining[..idx];
                            int partTokens = Tokenizer.CountTokens(part);
                            sentencesWithTokens.Add((part, page, partTokens));

                            remaining = (idx < remaining.Length)
                                ? remaining.Substring(idx).TrimStart()
                                : string.Empty;
                        }
                    }
                }
            }

            // 4. Sliding-window chunking with token-accurate overlap
            var result = new List<(string Chunk, List<int> Pages, int TokenCount)>();
            var buffer = new Queue<(string Sentence, int Page, int Tokens)>();
            int currentTokens = 0;

            foreach (var item in sentencesWithTokens)
            {
                if (currentTokens + item.Tokens > MaxTokens && buffer.Count > 0)
                {
                    Flush(buffer, result);

                    // shrink head until overlap satisfied
                    while (buffer.Count > 0 && currentTokens > OverlapTokens)
                    {
                        var removed = buffer.Dequeue();
                        currentTokens -= removed.Tokens;
                    }
                }

                buffer.Enqueue(item);
                currentTokens += item.Tokens;
            }

            if (buffer.Count > 0)
                Flush(buffer, result);

            return result;
        }

        private static void Flush(
            Queue<(string Sentence, int Page, int Tokens)> buffer,
            List<(string Chunk, List<int> Pages, int TokenCount)> result)
        {
            string text = string.Join(" ", buffer.Select(x => x.Sentence));
            var pages = buffer.Select(x => x.Page).Distinct().OrderBy(x => x).ToList();
            int tokens = buffer.Sum(x => x.Tokens);

            result.Add((text, pages, tokens));
        }

        private static bool EndsWithAbbreviation(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return false;

            var m = AbbreviationTail.Match(s);
            return m.Success && Abbreviations.Contains(m.Groups[1].Value);
        }

        private static string NormalizeWhitespace(string input)
        {
            if (string.IsNullOrEmpty(input)) return input;

            input = input.Replace("\r\n", "\n").Replace("\t", " ");
            input = MultiSpace.Replace(input, " ");
            input = MultiNewline.Replace(input, "\n\n");

            return input.Trim();
        }
    }
}

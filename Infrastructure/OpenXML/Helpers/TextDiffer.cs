using CS.Base.Domain.MicrosoftDocument.Word;
using CS.Base.Enums.MicrosoftDocument.Word;
using DiffPlex;
using DiffPlex.DiffBuilder;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace CS.Infra.OpenXML.Helpers
{
    public class TextDiffer
    {
        private readonly InlineDiffBuilder _diffBuilder;

        public TextDiffer()
        {
            _diffBuilder = new InlineDiffBuilder(new Differ());
        }

        public List<TextChange> Diff(string oldText, string newText)
        {
            var oldTokens = Tokenize(oldText);
            var newTokens = Tokenize(newText);

            var diff = _diffBuilder.BuildDiffModel(
                string.Join("\n", oldTokens),
                string.Join("\n", newTokens)
            );

            var groupedChanges = new List<TextChange>();

            foreach (var piece in diff.Lines)
            {
                if (string.IsNullOrEmpty(piece.Text))
                    continue;

                // Map DiffPlex's ChangeType to your custom TextChangeType
                TextChangeType mappedType = piece.Type switch
                {
                    DiffPlex.DiffBuilder.Model.ChangeType.Inserted => TextChangeType.Inserted,
                    DiffPlex.DiffBuilder.Model.ChangeType.Deleted => TextChangeType.Deleted,
                    _ => TextChangeType.Unchanged
                };

                if (groupedChanges.Any() && groupedChanges.Last().Type == mappedType)
                {
                    groupedChanges.Last().Text += piece.Text;
                }
                else
                {
                    groupedChanges.Add(new TextChange { Type = mappedType, Text = piece.Text });
                }
            }

            return groupedChanges;
        }

        // Smarter Tokenization - Groups trailing spaces with words (Fix 5)
        private List<string> Tokenize(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return new List<string>();

            var tokens = new List<string>();
            // Matches words+spaces OR punctuation+spaces OR spaces
            var matches = Regex.Matches(text, @"\w+\s*|[^\w\s]\s*|\s+");

            foreach (Match match in matches)
            {
                tokens.Add(match.Value.Replace("\n", "").Replace("\r", ""));
            }

            return tokens;
        }

        public static string Normalize(string text)
        {
            return Regex.Replace(text ?? "", @"\s+", " ").Trim();
        }
    }
}

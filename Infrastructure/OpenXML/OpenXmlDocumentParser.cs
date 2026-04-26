/*using CS.Base.Domain.OpenXML;
using CS.Base.Interfaces.OpenXML;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace CS.Infra.OpenXML
{
    public class OpenXmlDocumentParser : IDocumentParser
    {
        public List<DocumentNode> Parse(string filePath)
        {
            using var wordDoc = WordprocessingDocument.Open(filePath, false);
            var body = wordDoc.MainDocumentPart.Document.Body;

            var rootNodes = new List<DocumentNode>();
            var stack = new Stack<DocumentNode>();

            int orderIndex = 0;

            // 1. Initialize a "Preamble" node. 
            // Legal docs often have text before "Article 1" (e.g., "This Agreement is made on...").
            // We capture this so it doesn't get lost.
            var currentContentNode = new DocumentNode
            {
                Level = 0, // Root level
                HeadingText = "PREAMBLE",
                NodeNumber = "0",
                OrderIndex = orderIndex++,
                HeadingElement = null // Virtual node, no specific heading element
            };

            stack.Push(currentContentNode);

            // 2. Iterate linearly through the document
            foreach (var element in body.Elements())
            {
                // We typically only care about Paragraphs and Tables at the root level
                if (element is Paragraph p)
                {
                    ProcessParagraph(p, stack, rootNodes, ref orderIndex);
                }
                else if (element is Table t)
                {
                    // Tables are always treated as content of the current clause
                    AddContentToCurrentNode(stack.Peek(), t, "[TABLE placeholder]");
                }
            }

            // 3. Finalize Preamble
            // If the stack still has the preamble and it has content, add it to roots.
            if (stack.Count > 0)
            {
                var bottomNode = stack.Last(); // Get the base of the stack
                if (bottomNode.Level == 0 && (bottomNode.ContentElements.Any() || !string.IsNullOrEmpty(bottomNode.HeadingText)))
                {
                    // Only add preamble if it actually captured text or wasn't just a dummy
                    if (!rootNodes.Contains(bottomNode))
                        rootNodes.Insert(0, bottomNode);
                }
            }

            return rootNodes;
        }

        public List<DocumentNode> Parse(Stream inputStream)
        {
            using var wordDoc = WordprocessingDocument.Open(inputStream, false);
            var body = wordDoc.MainDocumentPart.Document.Body;

            var rootNodes = new List<DocumentNode>();
            var stack = new Stack<DocumentNode>();

            int orderIndex = 0;

            // 1. Initialize a "Preamble" node. 
            // Legal docs often have text before "Article 1" (e.g., "This Agreement is made on...").
            // We capture this so it doesn't get lost.
            var currentContentNode = new DocumentNode
            {
                Level = 0, // Root level
                HeadingText = "PREAMBLE",
                NodeNumber = "0",
                OrderIndex = orderIndex++,
                HeadingElement = null // Virtual node, no specific heading element
            };

            stack.Push(currentContentNode);

            // 2. Iterate linearly through the document
            foreach (var element in body.Elements())
            {
                // We typically only care about Paragraphs and Tables at the root level
                if (element is Paragraph p)
                {
                    ProcessParagraph(p, stack, rootNodes, ref orderIndex);
                }
                else if (element is Table t)
                {
                    // Tables are always treated as content of the current clause
                    AddContentToCurrentNode(stack.Peek(), t, "[TABLE placeholder]");
                }
            }

            // 3. Finalize Preamble
            // If the stack still has the preamble and it has content, add it to roots.
            if (stack.Count > 0)
            {
                var bottomNode = stack.Last(); // Get the base of the stack
                if (bottomNode.Level == 0 && (bottomNode.ContentElements.Any() || !string.IsNullOrEmpty(bottomNode.HeadingText)))
                {
                    // Only add preamble if it actually captured text or wasn't just a dummy
                    if (!rootNodes.Contains(bottomNode))
                        rootNodes.Insert(0, bottomNode);
                }
            }

            return rootNodes;
        }

        private void ProcessParagraph(
            Paragraph paragraph,
            Stack<DocumentNode> stack,
            List<DocumentNode> rootNodes,
            ref int orderIndex)
        {
            string text = paragraph.InnerText?.Trim();
            if (string.IsNullOrEmpty(text)) return; // Skip empty lines (optional)

            // A. Check if this paragraph is a Structural Header
            int? newLevel = DetectStructuralLevel(paragraph, text);

            if (newLevel.HasValue)
            {
                // --- NEW CLAUSE START ---

                var newNode = new DocumentNode
                {
                    Level = newLevel.Value,
                    NodeNumber = ExtractNodeNumber(text),
                    HeadingText = text,
                    BodyText = text,
                    OriginalBodyText = text,   // <--- Initialize match
                    HeadingElement = paragraph.CloneNode(true), // Store copy or reference depending on need
                    OrderIndex = orderIndex++
                };

                // 1. Pop stack until we find the direct parent (Level must be strictly less)
                // Example: If current is 1.1 (L2) and we find 1.2 (L2), pop 1.1.
                // Example: If current is 1.1.1 (L3) and we find 2. (L1), pop 1.1.1 and 1.1.
                while (stack.Count > 0 && stack.Peek().Level >= newLevel.Value)
                {
                    stack.Pop();
                }

                // 2. Add to Parent or Root
                if (stack.Count > 0)
                {
                    var parent = stack.Peek();
                    newNode.ParentId = parent.Id;
                    parent.Children.Add(newNode);
                }
                else
                {
                    rootNodes.Add(newNode);
                }

                // 3. Push new node as the "Active" context
                stack.Push(newNode);
            }
            else
            {
                // --- BODY CONTENT ---
                // This is not a header, so it belongs to the active node on the stack.
                if (stack.Count > 0)
                {
                    AddContentToCurrentNode(stack.Peek(), paragraph, text);
                }
            }
        }

        private void AddContentToCurrentNode(DocumentNode node, OpenXmlElement element, string text)
        {
            // Add the element to the list (for future replacement logic)
            node.ContentElements.Add(element.CloneNode(true));

            // Aggregate text for the LLM
            if (!string.IsNullOrEmpty(node.BodyText))
            {
                node.BodyText += Environment.NewLine;
                node.OriginalBodyText += Environment.NewLine; // Keep in sync during parse
            }

            node.BodyText += text;
            node.OriginalBodyText += text; // Store snapshot
        }

        // --- DETECTION LOGIC (Heuristics) ---

        private int? DetectStructuralLevel(Paragraph p, string text)
        {
            // 1. Word Styles (Heading 1, Heading 2...) - Most reliable if used
            var styleLevel = GetHeadingStyleLevel(p);
            if (styleLevel.HasValue) return styleLevel.Value;

            // 2. Regex Numbering (Specific to Legal Docs)
            var regexLevel = GetLegalNumberingLevel(text);
            if (regexLevel.HasValue) return regexLevel.Value;

            // 3. Formatting Heuristic (ALL CAPS usually means Article or Section)
            if (IsAllCapsHeading(text)) return 1;

            // 4. Formatting Heuristic (Bold + Short + No terminal punctuation)
            // This is aggressive; enable only if docs are very poorly formatted.
            // if (IsBoldHeading(p, text)) return stack.Peek().Level + 1;

            return null; // It's body text
        }

        private int? GetHeadingStyleLevel(Paragraph p)
        {
            var styleId = p.ParagraphProperties?.ParagraphStyleId?.Val?.Value;
            if (styleId != null && styleId.StartsWith("Heading", StringComparison.OrdinalIgnoreCase))
            {
                if (int.TryParse(styleId.Replace("Heading", "", StringComparison.OrdinalIgnoreCase), out int level))
                    return level;
            }
            return null;
        }

        private int? GetLegalNumberingLevel(string text)
        {
            // Level 1: "ARTICLE 1", "SECTION I", "1."
            // Matches: "1. Heading", "Article 1", "Section 5.2" (Treating major sections as L1)
            if (Regex.IsMatch(text, @"^(ARTICLE|SECTION)\s+[IVX0-9]+", RegexOptions.IgnoreCase)) return 1;
            if (Regex.IsMatch(text, @"^\d+\.\s")) return 1;

            // Level 2: "1.1", "1.1."
            if (Regex.IsMatch(text, @"^\d+\.\d+(\.|\s|$)")) return 2;

            // Level 3: "1.1.1"
            if (Regex.IsMatch(text, @"^\d+\.\d+\.\d+")) return 3;

            // Level 4: "(a)", "(b)" - Very common in legal
            if (Regex.IsMatch(text, @"^\([a-z]\)\s")) return 4;

            // Level 5: "(i)", "(ii)"
            if (Regex.IsMatch(text, @"^\([ivx]+\)\s")) return 5;

            return null;
        }

        private bool IsAllCapsHeading(string text)
        {
            if (text.Length < 4) return false;
            // Must contain letters, be all upper, not be a long sentence (<= 10 words)
            return text.Any(char.IsLetter) &&
                   text.ToUpper() == text &&
                   text.Split(' ').Length <= 10 &&
                   !text.TrimEnd().EndsWith(".");
        }

        private string ExtractNodeNumber(string text)
        {
            // Extracts the numbering part for the NodeNumber property
            var match = Regex.Match(text, @"^((ARTICLE|SECTION)\s+[IVX0-9]+|(\d+(\.\d+)*)|\([a-z0-9]+\))", RegexOptions.IgnoreCase);
            return match.Success ? match.Value : "";
        }
    }
}*/

// Gemini

/*using CS.Base.Domain.OpenXML;
using CS.Base.Interfaces.OpenXML;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace CS.Infra.OpenXML
{
    public class OpenXmlDocumentParser : IDocumentParser
    {
        public List<DocumentNode> Parse(string filePath)
        {
            using var wordDoc = WordprocessingDocument.Open(filePath, false);
            var body = wordDoc.MainDocumentPart.Document.Body;

            var rootNodes = new List<DocumentNode>();
            var stack = new Stack<DocumentNode>();

            int orderIndex = 0;

            var preamble = new DocumentNode
            {
                Level = 0,
                HeadingText = "PREAMBLE",
                NodeNumber = "0",
                OrderIndex = orderIndex++
            };

            stack.Push(preamble);

            foreach (var element in body.Elements())
            {
                if (element is Paragraph p)
                {
                    ProcessParagraph(p, stack, rootNodes, ref orderIndex);
                }
                else if (element is Table t)
                {
                    var node = stack.Peek();
                    node.ContentElements.Add(t.CloneNode(true));

                    // Improved for DiffPlex: Actually diffing table contents instead of ignoring them
                    string tableText = ExtractTableText(t);
                    AppendTextToNode(node, tableText);
                }
            }

            if (preamble.ContentElements.Any())
                rootNodes.Insert(0, preamble);

            return rootNodes;
        }
        public List<DocumentNode> Parse(Stream inputStream)
        {
            using var wordDoc = WordprocessingDocument.Open(inputStream, false);
            var body = wordDoc.MainDocumentPart.Document.Body;

            var rootNodes = new List<DocumentNode>();
            var stack = new Stack<DocumentNode>();

            int orderIndex = 0;

            var preamble = new DocumentNode
            {
                Level = 0,
                HeadingText = "PREAMBLE",
                NodeNumber = "0",
                OrderIndex = orderIndex++
            };

            stack.Push(preamble);

            foreach (var element in body.Elements())
            {
                if (element is Paragraph p)
                {
                    ProcessParagraph(p, stack, rootNodes, ref orderIndex);
                }
                else if (element is Table t)
                {
                    var node = stack.Peek();
                    node.ContentElements.Add(t.CloneNode(true));

                    // Improved for DiffPlex: Actually diffing table contents instead of ignoring them
                    string tableText = ExtractTableText(t);
                    AppendTextToNode(node, tableText);
                }
            }

            if (preamble.ContentElements.Any())
                rootNodes.Insert(0, preamble);

            return rootNodes;
        }
        private void ProcessParagraph(
            Paragraph paragraph,
            Stack<DocumentNode> stack,
            List<DocumentNode> rootNodes,
            ref int orderIndex)
        {
            // Reverted back to the highly safe InnerText to ensure no crashes
            var rawText = paragraph.InnerText;
            var text = NormalizeText(rawText);

            if (string.IsNullOrWhiteSpace(text))
                return;

            var segments = SplitIntoLegalSegments(text);

            foreach (var segment in segments)
            {
                ProcessSegment(segment, paragraph, stack, rootNodes, ref orderIndex);
            }
        }

        private void ProcessSegment(
            string text,
            Paragraph paragraph,
            Stack<DocumentNode> stack,
            List<DocumentNode> rootNodes,
            ref int orderIndex)
        {
            int? newLevel = DetectStructuralLevel(paragraph, text);

            if (newLevel.HasValue)
            {
                var node = new DocumentNode
                {
                    Level = newLevel.Value,
                    NodeNumber = ExtractNodeNumber(text),
                    HeadingText = text,
                    BodyText = text,
                    OriginalBodyText = text,
                    HeadingElement = paragraph.CloneNode(true),
                    OrderIndex = orderIndex++
                };

                while (stack.Count > 0 && stack.Peek().Level >= node.Level)
                    stack.Pop();

                if (stack.Count > 0)
                {
                    var parent = stack.Peek();
                    node.ParentId = parent.Id;
                    parent.Children.Add(node);
                }
                else
                {
                    rootNodes.Add(node);
                }

                stack.Push(node);
            }
            else
            {
                if (stack.Count > 0)
                {
                    var node = stack.Peek();

                    // Only append the XML element if we haven't already added it for this segment loop
                    // (Saves memory without breaking the XML tree)
                    if (node.ContentElements.Count == 0 || node.ContentElements.Last().OuterXml != paragraph.OuterXml)
                    {
                        node.ContentElements.Add(paragraph.CloneNode(true));
                    }

                    var sentences = SplitSentences(text);

                    foreach (var sentence in sentences)
                    {
                        AppendTextToNode(node, sentence);
                    }
                }
            }
        }

        private void AppendTextToNode(DocumentNode node, string text)
        {
            if (!string.IsNullOrWhiteSpace(node.BodyText))
            {
                node.BodyText += Environment.NewLine;
                node.OriginalBodyText += Environment.NewLine;
            }

            node.BodyText += text;
            node.OriginalBodyText += text;
        }

        // -------------------------
        // TEXT EXTRACTION & NORMALIZATION
        // -------------------------

        private string ExtractTableText(Table table)
        {
            var rows = table.Elements<TableRow>();
            var tableText = new List<string>();

            foreach (var row in rows)
            {
                var cells = row.Elements<TableCell>();
                // Safely grab cell text and separate with a pipe delimiter for Diffplex
                var cellTexts = cells.Select(c => NormalizeText(c.InnerText));
                tableText.Add(string.Join(" | ", cellTexts));
            }

            return string.Join(Environment.NewLine, tableText);
        }

        private string NormalizeText(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return "";

            return Regex.Replace(text, @"\s+", " ").Trim();
        }

        // -------------------------
        // SEGMENTATION
        // -------------------------

        private List<string> SplitIntoLegalSegments(string text)
        {
            var segments = Regex.Split(
                text,
                @"(?=\([a-z]\)\s)|(?=\([ivx]+\)\s)|(?=\d+\.\d+\.\d+)|(?=\d+\.\d+)",
                RegexOptions.IgnoreCase
            );

            return segments
                .Select(s => s.Trim())
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .ToList();
        }

        private List<string> SplitSentences(string text)
        {
            // CRASH FIX: Flattened the regex. This safely ignores common legal abbreviations (e.g., Mr. or e.g.) 
            // without using syntax that crashes the .NET Regex engine.
            string pattern = @"(?<!\b(?:Mr|Mrs|Ms|Dr|Prof|Rev|Capt|St|Inc|Ltd|Co|Corp|vs|v|etc|No|Nos|Sec)\.)(?<!e\.g\.)(?<!i\.e\.)(?<=\.)\s+(?=[A-Z])|(?<=[;])\s+";

            return Regex.Split(text, pattern)
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(x => x.Trim())
                .ToList();
        }

        // -------------------------
        // HEADING DETECTION
        // -------------------------

        private int? DetectStructuralLevel(Paragraph p, string text)
        {
            var styleLevel = GetHeadingStyleLevel(p);
            if (styleLevel.HasValue)
                return styleLevel.Value;

            var listLevel = GetNumberingLevel(p);
            if (listLevel.HasValue)
                return listLevel.Value;

            var regexLevel = GetLegalNumberingLevel(text);
            if (regexLevel.HasValue)
                return regexLevel.Value;

            if (IsAllCapsHeading(text))
                return 1;

            return null;
        }

        private int? GetHeadingStyleLevel(Paragraph p)
        {
            var styleId = p.ParagraphProperties?.ParagraphStyleId?.Val?.Value;

            if (styleId != null &&
                styleId.StartsWith("Heading", StringComparison.OrdinalIgnoreCase))
            {
                var match = Regex.Match(styleId, @"\d+$");
                if (match.Success && int.TryParse(match.Value, out int level))
                    return level;
            }

            return null;
        }

        private int? GetNumberingLevel(Paragraph p)
        {
            var numProps = p.ParagraphProperties?.NumberingProperties;

            if (numProps?.NumberingLevelReference != null)
                return numProps.NumberingLevelReference.Val + 2;

            return null;
        }

        private int? GetLegalNumberingLevel(string text)
        {
            if (Regex.IsMatch(text, @"^(ARTICLE|SECTION)\s+[IVX0-9]+", RegexOptions.IgnoreCase))
                return 1;

            if (Regex.IsMatch(text, @"^\d+(\.\d+)*(\([a-z]\))?"))
            {
                var dots = text.TakeWhile(c => char.IsDigit(c) || c == '.').Count(c => c == '.');
                return dots + 1;
            }

            if (Regex.IsMatch(text, @"^\([a-z]\)\s"))
                return 4;

            if (Regex.IsMatch(text, @"^\([ivx]+\)\s"))
                return 5;

            return null;
        }

        private bool IsAllCapsHeading(string text)
        {
            if (text.Length < 4)
                return false;

            return text.Any(char.IsLetter) &&
                   text.ToUpper() == text &&
                   text.Split(' ').Length <= 10 &&
                   !text.EndsWith(".");
        }

        // -------------------------
        // NODE NUMBER EXTRACTION
        // -------------------------

        private string ExtractNodeNumber(string text)
        {
            var match = Regex.Match(
                text,
                @"^((ARTICLE|SECTION)\s+[IVX0-9]+|\d+(\.\d+)*|\([a-z0-9]+\))",
                RegexOptions.IgnoreCase);

            return match.Success ? match.Value : "";
        }
    }
}*/

// ChatGPT

using CS.Base.Domain.MicrosoftDocument;
using CS.Base.Domain.MicrosoftDocument.Word;
using CS.Base.Domain.OpenXML;
using CS.Base.Interfaces.OpenXML;
using CS.Infra.OpenXML.Helpers;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using ListItem = CS.Base.Domain.MicrosoftDocument.Word.ListItem;
using TableCell = CS.Base.Domain.MicrosoftDocument.Word.TableCell;
using TableRow = CS.Base.Domain.MicrosoftDocument.Word.TableRow;

namespace CS.Infra.OpenXML
{
    public class OpenXmlDocumentParser : IDocumentParser
    {
        public List<DocumentNode> Parse(string filePath)
        {
            using var doc = WordprocessingDocument.Open(filePath, false);
            var body = doc.MainDocumentPart.Document.Body;

            var rootNodes = new List<DocumentNode>();
            var stack = new Stack<DocumentNode>();

            int orderIndex = 0;

            var preamble = new DocumentNode
            {
                Level = 0,
                HeadingText = "PREAMBLE",
                NodeNumber = "0",
                OrderIndex = orderIndex++
            };

            stack.Push(preamble);
            rootNodes.Add(preamble);

            foreach (var element in body.Elements())
            {
                if (element is Paragraph p)
                    ProcessParagraph(p, stack, rootNodes, ref orderIndex);

                else if (element is Table t)
                    AddContent(stack.Peek(), t, "[TABLE]");
            }

            return rootNodes;
        }
        public List<DocumentNode> ParseDocStream(Stream inputStream)
        {
            using var doc = WordprocessingDocument.Open(inputStream, false);
            var body = doc.MainDocumentPart.Document.Body;

            var rootNodes = new List<DocumentNode>();
            var stack = new Stack<DocumentNode>();

            int orderIndex = 0;

            var preamble = new DocumentNode
            {
                Level = 0,
                HeadingText = "PREAMBLE",
                NodeNumber = "0",
                OrderIndex = orderIndex++
            };

            stack.Push(preamble);
            rootNodes.Add(preamble);

            foreach (var element in body.Elements())
            {
                if (element is Paragraph p)
                    ProcessParagraph(p, stack, rootNodes, ref orderIndex);

                else if (element is Table t)
                    AddContent(stack.Peek(), t, "[TABLE]");
            }

            return rootNodes;
        }
        private void ProcessParagraph(Paragraph paragraph, Stack<DocumentNode> stack, List<DocumentNode> rootNodes, ref int orderIndex)
        {
            var raw = paragraph.InnerText;
            var text = NormalizeText(raw);

            if (string.IsNullOrWhiteSpace(text))
                return;

            // FIRST detect structure
            var level = DetectLevel(paragraph, text);

            if (level.HasValue)
            {
                var node = new DocumentNode
                {
                    Level = level.Value,
                    NodeNumber = ExtractNodeNumber(text),
                    HeadingText = text,
                    BodyText = text,
                    OriginalBodyText = text,
                    HeadingElement = paragraph.CloneNode(true),
                    OrderIndex = orderIndex++
                };

                while (stack.Count > 0 && stack.Peek().Level >= node.Level)
                    stack.Pop();

                var parent = stack.Peek();
                node.ParentId = parent.Id;

                parent.Children.Add(node);

                stack.Push(node);

                return;
            }

            // BODY TEXT (belongs to current clause)
            var sentences = SplitSentences(text);

            foreach (var sentence in sentences)
            {
                AddContent(stack.Peek(), paragraph, sentence);
            }
        }

        private void AddContent(DocumentNode node, OpenXmlElement element, string text)
        {
            node.ContentElements.Add(element.CloneNode(true));

            if (!string.IsNullOrEmpty(node.BodyText))
            {
                node.BodyText += Environment.NewLine;
                node.OriginalBodyText += Environment.NewLine;
            }

            node.BodyText += text;
            node.OriginalBodyText += text;
        }

        // --------------------------
        // NORMALIZATION
        // --------------------------

        private string NormalizeText(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return "";

            text = Regex.Replace(text, @"\s+", " ");
            return text.Trim();
        }

        // --------------------------
        // SEGMENTATION
        // --------------------------

        private List<string> SegmentClause(string text)
        {
            var segments = new List<string>();

            var parts = Regex.Split(
                text,
                @"(?=\([a-z]\))|(?=\([ivx]+\))|(?=\([A-Z]\))|(?=\d+\.\d+)|(?=\d+\.\d+\.\d+)",
                RegexOptions.IgnoreCase);

            foreach (var p in parts)
            {
                var t = p.Trim();

                if (!string.IsNullOrWhiteSpace(t))
                    segments.Add(t);
            }

            return segments;
        }

        private List<string> SplitSentences(string text)
        {
            return Regex.Split(text, @"(?<=[.;])\s+")
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .ToList();
        }

        // --------------------------
        // LEVEL DETECTION
        // --------------------------

        private int? DetectLevel(Paragraph p, string text)
        {
            var style = GetHeadingStyle(p);
            if (style.HasValue)
                return style;

            var list = GetWordListLevel(p);
            if (list.HasValue)
                return list;

            var regex = GetLegalLevel(text);
            if (regex.HasValue)
                return regex;

            if (IsAllCapsHeading(text))
                return 1;

            return null;
        }

        private int? GetHeadingStyle(Paragraph p)
        {
            var style = p.ParagraphProperties?.ParagraphStyleId?.Val?.Value;

            if (style != null &&
                style.StartsWith("Heading", StringComparison.OrdinalIgnoreCase))
            {
                if (int.TryParse(style.Replace("Heading", ""), out int level))
                    return level;
            }

            return null;
        }

        private int? GetWordListLevel(Paragraph p)
        {
            var num = p.ParagraphProperties?.NumberingProperties;

            if (num?.NumberingLevelReference != null)
                return num.NumberingLevelReference.Val + 2;

            return null;
        }

        private int? GetLegalLevel(string text)
        {
            if (Regex.IsMatch(text, @"^(ARTICLE|SECTION)\s+[IVX0-9]+", RegexOptions.IgnoreCase))
                return 1;

            var match = Regex.Match(text, @"^\d+(\.\d+)*");

            if (match.Success)
            {
                var depth = match.Value.Count(c => c == '.');
                return depth + 1;
            }

            if (Regex.IsMatch(text, @"^\([a-z]\)"))
                return 4;

            if (Regex.IsMatch(text, @"^\([ivx]+\)"))
                return 5;

            return null;
        }

        private bool IsAllCapsHeading(string text)
        {
            if (text.Length < 5)
                return false;

            return text.Any(char.IsLetter)
                && text.ToUpper() == text
                && text.Split(' ').Length <= 10
                && !text.EndsWith(".");
        }

        // --------------------------
        // NODE NUMBER EXTRACTION
        // --------------------------

        private string ExtractNodeNumber(string text)
        {
            var match = Regex.Match(
                text,
                @"^((ARTICLE|SECTION)\s+[IVX0-9]+|\d+(\.\d+)*|\([a-zA-Z0-9]+\))",
                RegexOptions.IgnoreCase);

            return match.Success ? match.Value : "";
        }

        public List<ParagraphInfo> ParseParagraphs(string filePath)
        {
            /*var paragraphs = new List<ParagraphInfo>();

            using var doc = WordprocessingDocument.Open(filePath, false);

            foreach (var p in doc.MainDocumentPart.Document.Body.Elements<Paragraph>())
            {
                var text = p.InnerText?.Trim();

                if (string.IsNullOrWhiteSpace(text))
                    continue;

                var numbering = p.ParagraphProperties?.NumberingProperties;

                paragraphs.Add(new ParagraphInfo
                {
                    Text = text,
                    NumberingLevel = numbering?.NumberingLevelReference?.Val?.Value,
                    NumberingText = null,
                    Style = p.ParagraphProperties?.ParagraphStyleId?.Val?.Value
                });
            }

            return paragraphs;*/
            
            var result = new List<ParagraphInfo>();

            using var doc = WordprocessingDocument.Open(filePath, false);

            var numberingPart = doc.MainDocumentPart.NumberingDefinitionsPart;

            var numberingEngine = numberingPart != null
                ? new NumberingEngine(numberingPart)
                : null;

            foreach (var p in doc.MainDocumentPart.Document.Body.Elements<Paragraph>())
            {
                var text = p.InnerText?.Trim();

                if (string.IsNullOrWhiteSpace(text))
                    continue;

                var numProp = p.ParagraphProperties?.NumberingProperties;

                int? numId = numProp?.NumberingId?.Val?.Value;
                int? ilvl = numProp?.NumberingLevelReference?.Val?.Value;

                string resolvedNumber = null;

                if (numId.HasValue && ilvl.HasValue && numberingEngine != null)
                {
                    //resolvedNumber = numberingEngine.Resolve(numId.Value, ilvl.Value);
                    // Commented because is incompatible with new numbering engine
                }

                result.Add(new ParagraphInfo
                {
                    Text = text,
                    NumberingLevel = ilvl,
                    NumberingId = numId,
                    ResolvedNumber = resolvedNumber,
                    Style = p.ParagraphProperties?.ParagraphStyleId?.Val?.Value
                });
            }

            return result;
        }
        public DocumentModel ParseDocument(string filePath)
        {
            using var doc = WordprocessingDocument.Open(filePath, false);

            var body = doc.MainDocumentPart.Document.Body;

            var context = new ParserContext(doc);

            var blocks = new List<Block>();
            var listAccumulator = new ListAccumulator();

            // 🔥 Numbering engine (correct)
            var engine = new NumberingEngine(doc.MainDocumentPart.NumberingDefinitionsPart);

            // 🔥 NEW: paragraph index tracker
            int paragraphIndex = 0;

            foreach (var element in body.Elements())
            {
                if (element is Paragraph p)
                {
                    if (IsListParagraph(p))
                    {
                        // 🔥 pass paragraphIndex into accumulator
                        if (!listAccumulator.TryAdd(p, context, paragraphIndex))
                        {
                            FlushList(blocks, listAccumulator, engine, context);

                            listAccumulator.TryAdd(p, context, paragraphIndex);
                        }

                        paragraphIndex++; // 🔥 ALWAYS increment
                        continue;
                    }
                    else
                    {
                        FlushList(blocks, listAccumulator, engine, context);

                        var parsedBlocks = ParseParagraph(p, context);

                        foreach (var block in parsedBlocks)
                        {
                            if (block is ParagraphBlock pb)
                            {
                                pb.ParagraphIndex = paragraphIndex; // 🔥 assign here
                            }

                            blocks.Add(block);
                        }

                        paragraphIndex++; // 🔥 ALWAYS increment
                    }
                }
                else
                {
                    FlushList(blocks, listAccumulator, engine, context);

                    blocks.AddRange(ParseElement(element, context));
                }
            }

            // final flush
            FlushList(blocks, listAccumulator, engine, context);

            return new DocumentModel
            {
                Name = Path.GetFileName(filePath),
                Blocks = blocks
            };
        }
        public DocumentModel ParseDocumentStream(Stream inputStream, string filePath)
        {
            using var doc = WordprocessingDocument.Open(inputStream, false);

            var body = doc.MainDocumentPart.Document.Body;

            var context = new ParserContext(doc);

            var blocks = new List<Block>();
            var listAccumulator = new ListAccumulator();

            // 🔥 Numbering engine (correct)
            var engine = new NumberingEngine(doc.MainDocumentPart.NumberingDefinitionsPart);

            // 🔥 NEW: paragraph index tracker
            int paragraphIndex = 0;

            foreach (var element in body.Elements())
            {
                if (element is Paragraph p)
                {
                    if (IsListParagraph(p))
                    {
                        // 🔥 pass paragraphIndex into accumulator
                        if (!listAccumulator.TryAdd(p, context, paragraphIndex))
                        {
                            FlushList(blocks, listAccumulator, engine, context);

                            listAccumulator.TryAdd(p, context, paragraphIndex);
                        }

                        paragraphIndex++; // 🔥 ALWAYS increment
                        continue;
                    }
                    else
                    {
                        FlushList(blocks, listAccumulator, engine, context);

                        var parsedBlocks = ParseParagraph(p, context);

                        foreach (var block in parsedBlocks)
                        {
                            if (block is ParagraphBlock pb)
                            {
                                pb.ParagraphIndex = paragraphIndex; // 🔥 assign here
                            }

                            blocks.Add(block);
                        }

                        paragraphIndex++; // 🔥 ALWAYS increment
                    }
                }
                else
                {
                    FlushList(blocks, listAccumulator, engine, context);

                    blocks.AddRange(ParseElement(element, context));
                }
            }

            // final flush
            FlushList(blocks, listAccumulator, engine, context);

            return new DocumentModel
            {
                Name = Path.GetFileName(filePath),
                Blocks = blocks
            };
        }
        private IEnumerable<Block> ParseElement(OpenXmlElement element, ParserContext context)
        {
            switch (element)
            {
                case Paragraph p:
                    return ParseParagraph(p, context);

                case Table t:
                    return new[] { ParseTable(t) };

                default:
                    return Enumerable.Empty<Block>();
            }
        }
        private IEnumerable<Block> ParseParagraph(Paragraph p, ParserContext context)
        {
            string text = GetInnerText(p);

            if (string.IsNullOrWhiteSpace(text))
                return Enumerable.Empty<Block>();

            // 1️⃣ Detect Heading
            var headingLevel = GetHeadingLevel(p, context);
            if (headingLevel > 0)
            {
                return new[]
                {
            new HeadingBlock
            {
                Text = text,
                Level = headingLevel
            }
        };
            }

            // 2️⃣ Detect List Item
            if (IsListParagraph(p))
            {
                return HandleListItem(p, context);
            }

            // 3️⃣ Default → Paragraph
            return new[]
            {
                new ParagraphBlock
                {
                    Text = text
                }
            };
        }
        private string GetInnerText(Paragraph p)
        {
            return string.Concat(
                p.Descendants<Text>()
                 .Select(t => t.Text)
            );
        }
        private int GetHeadingLevel(Paragraph p, ParserContext context)
        {
            var styleId = p.ParagraphProperties?
                            .ParagraphStyleId?
                            .Val?.Value;

            if (styleId == null)
                return 0;

            if (styleId.StartsWith("Heading"))
            {
                if (int.TryParse(styleId.Replace("Heading", ""), out int level))
                    return level;
            }

            return 0;
        }
        private bool IsListParagraph(Paragraph p)
        {
            return p.ParagraphProperties?
                    .NumberingProperties != null;
        }
        private IEnumerable<Block> HandleListItem(Paragraph p, ParserContext context)
        {
            var listBlock = new ListBlock
            {
                IsOrdered = true // refine later
            };

            var item = new ListItem
            {
                Text = GetInnerText(p),
                Level = GetListLevel(p)
            };

            listBlock.Items.Add(item);

            return new[] { listBlock };
        }
        private int GetListLevel(Paragraph p)
        {
            return p.ParagraphProperties?
                     .NumberingProperties?
                     .NumberingLevelReference?
                     .Val?.Value ?? 0;
        }
        private TableBlock ParseTable(Table table)
        {
            var tableBlock = new TableBlock();

            foreach (var row in table.TableRows)
            {
                var modelRow = new TableRow();

                foreach (var cell in row.TableCells)
                {
                    var text = string.Join("\n",
                        cell.Descendants<Paragraph>()
                            .Select(GetInnerText));

                    modelRow.Cells.Add(new TableCell
                    {
                        Text = text
                    });
                }

                tableBlock.Rows.Add(modelRow);
            }

            return tableBlock;
        }
        private void FlushList(List<Block> blocks, ListAccumulator listAccumulator, NumberingEngine engine, ParserContext context)
        {
            if (!listAccumulator.HasItems)
                return;

            var listBlock = listAccumulator.Build();

            // 🔥 Apply numbering using SAME engine
            engine.Apply(listBlock, context);

            blocks.Add(listBlock);

            listAccumulator.Reset();
        }
    }
}
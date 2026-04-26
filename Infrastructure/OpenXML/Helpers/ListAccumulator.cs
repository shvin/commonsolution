using CS.Base.Domain.MicrosoftDocument.Word;
using DocumentFormat.OpenXml.Wordprocessing;
using System;
using System.Collections.Generic;
using System.Linq;

using ListItem = CS.Base.Domain.MicrosoftDocument.Word.ListItem;

namespace CS.Infra.OpenXML.Helpers
{
    public class ListAccumulator
    {
        private List<(Paragraph Paragraph, int Index)> _items = new();
        private ParserContext _context;
        private int? _currentNumId;

        public bool HasItems => _items.Any();

        /// <summary>
        /// Try to add paragraph to current list.
        /// Returns FALSE if this paragraph belongs to a different list → caller must flush.
        /// </summary>
        public bool TryAdd(Paragraph p, ParserContext context, int paragraphIndex)
        {
            var numId = GetNumId(p);

            if (numId == null)
                return false;

            if (!_items.Any())
            {
                _context = context;
                _currentNumId = numId;
                _items.Add((p, paragraphIndex));
                return true;
            }

            // 🔥 EDGE CASE: new list detected
            if (_currentNumId != numId)
            {
                return false; // signal flush
            }

            _items.Add((p, paragraphIndex));
            return true;
        }

        public void Reset()
        {
            _items.Clear();
            _context = null;
            _currentNumId = null;
        }

        public ListBlock Build()
        {
            var listBlock = new ListBlock();

            if (!_items.Any())
                return listBlock;

            foreach (var (p, index) in _items)
            {
                var item = new ListItem
                {
                    Text = GetInnerText(p),
                    Level = GetListLevel(p),

                    // 🔥 CRITICAL: mapping back to DOCX
                    ParagraphIndex = index,

                    Metadata = new ListItemMetadata
                    {
                        Prefix = GetListPrefix(p, _context)
                    }
                };

                listBlock.Items.Add(item);
            }

            // 🔥 Use first paragraph as reference
            var firstParagraph = _items.First().Paragraph;

            listBlock.IsOrdered = DetectIfOrdered(firstParagraph, _context);
            listBlock.NumId = GetNumId(firstParagraph);

            return listBlock;
        }

        // ========================
        // 🔧 Helpers
        // ========================

        private int? GetNumId(Paragraph p)
        {
            return p.ParagraphProperties?
                    .NumberingProperties?
                    .NumberingId?
                    .Val?.Value;
        }

        private int GetListLevel(Paragraph p)
        {
            return p.ParagraphProperties?
                    .NumberingProperties?
                    .NumberingLevelReference?
                    .Val?.Value ?? 0;
        }

        private bool DetectIfOrdered(Paragraph p, ParserContext context)
        {
            var numId = GetNumId(p);
            var level = GetListLevel(p);

            if (numId == null || context?.NumberingPart == null)
                return false;

            var numbering = context.NumberingPart.Numbering;

            var num = numbering.Elements<NumberingInstance>()
                .FirstOrDefault(n => n.NumberID?.Value == numId);

            if (num?.AbstractNumId?.Val == null)
                return false;

            var abstractNum = numbering.Elements<AbstractNum>()
                .FirstOrDefault(a => a.AbstractNumberId?.Value == num.AbstractNumId.Val.Value);

            var lvl = abstractNum?.Elements<Level>()
                .FirstOrDefault(l => l.LevelIndex?.Value == level);

            var format = lvl?.NumberingFormat?.Val?.Value;

            return format != null && format != NumberFormatValues.Bullet;
        }

        private string GetListPrefix(Paragraph p, ParserContext context)
        {
            var numId = GetNumId(p);
            var level = GetListLevel(p);

            if (numId == null || context?.NumberingPart == null)
                return null;

            var numbering = context.NumberingPart.Numbering;

            var num = numbering.Elements<NumberingInstance>()
                .FirstOrDefault(n => n.NumberID?.Value == numId);

            if (num?.AbstractNumId?.Val == null)
                return null;

            var abstractNum = numbering.Elements<AbstractNum>()
                .FirstOrDefault(a => a.AbstractNumberId?.Value == num.AbstractNumId.Val.Value);

            var lvl = abstractNum?.Elements<Level>()
                .FirstOrDefault(l => l.LevelIndex?.Value == level);

            return lvl?.LevelText?.Val?.Value;
        }

        private string GetInnerText(Paragraph p)
        {
            return string.Concat(
                p.Descendants<Text>()
                 .Select(t => t.Text)
            );
        }
    }
}
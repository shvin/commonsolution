using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using DiffPlex;
using DiffPlex.DiffBuilder;
using DiffPlex.DiffBuilder.Model;
using CS.Base.Domain.MicrosoftDocument.Word;
using System.Text.RegularExpressions;
using DiffPlex.Helpers;
using CS.Base.Enums.MicrosoftDocument.Word;

namespace DiffPlex
{
    /*public class TrackChangesEngine
    {
        private readonly InlineDiffBuilder _diffBuilder;

        public TrackChangesEngine()
        {
            _diffBuilder = new InlineDiffBuilder(new Differ());
        }

        public void ApplyChanges(
            string docxPath,
            DocumentModel original,
            DocumentModel edited,
            string author = "User")
        {
            using var doc = WordprocessingDocument.Open(docxPath, true);

            EnableTrackRevisions(doc);

            var body = doc.MainDocumentPart.Document.Body;

            var paragraphs = body.Elements<Paragraph>().ToList();

            foreach (var editedBlock in edited.Blocks.OfType<ParagraphBlock>())
            {
                var originalBlock = original.Blocks
                    .OfType<ParagraphBlock>()
                    .FirstOrDefault(b => b.Id == editedBlock.Id);

                if (originalBlock == null)
                    continue;

                if (originalBlock.Text == editedBlock.Text)
                    continue;

                // 🔥 Locate paragraph by index
                var paragraph = paragraphs.ElementAtOrDefault(editedBlock.ParagraphIndex);

                if (paragraph == null)
                    continue;

                ApplyParagraphDiff(paragraph, originalBlock.Text, editedBlock.Text, author);
            }

            doc.MainDocumentPart.Document.Save();
        }

        // =====================================================
        // 🔥 APPLY DIFF TO PARAGRAPH
        // =====================================================
        private void ApplyParagraphDiff(
            Paragraph paragraph,
            string oldText,
            string newText,
            string author)
        {
            paragraph.RemoveAllChildren<Run>();

            var diff = _diffBuilder.BuildDiffModel(oldText, newText);

            var now = DateTime.UtcNow;

            foreach (var piece in diff.Lines)
            {
                switch (piece.Type)
                {
                    case ChangeType.Unchanged:
                        paragraph.Append(CreateRun(piece.Text));
                        break;

                    case ChangeType.Inserted:
                        paragraph.Append(CreateInsertedRun(piece.Text, author, now));
                        break;

                    case ChangeType.Deleted:
                        paragraph.Append(CreateDeletedRun(piece.Text, author, now));
                        break;
                }
            }
        }

        // =====================================================
        // 🔧 RUN HELPERS
        // =====================================================

        private Run CreateRun(string text)
        {
            return new Run(new Text(text) { Space = SpaceProcessingModeValues.Preserve });
        }

        private InsertedRun CreateInsertedRun(string text, string author, DateTime date)
        {
            return new InsertedRun(
                new Run(
                    new Text(text) { Space = SpaceProcessingModeValues.Preserve }
                )
            )
            {
                Author = author,
                Date = date
            };
        }

        private DeletedRun CreateDeletedRun(string text, string author, DateTime date)
        {
            return new DeletedRun(
                new Run(
                    new DeletedText(text) { Space = SpaceProcessingModeValues.Preserve }
                )
            )
            {
                Author = author,
                Date = date
            };
        }

        // =====================================================
        // 🔥 ENABLE TRACK CHANGES IN DOC
        // =====================================================
        private void EnableTrackRevisions(WordprocessingDocument doc)
        {
            var settingsPart = doc.MainDocumentPart.DocumentSettingsPart;

            if (settingsPart == null)
            {
                settingsPart = doc.MainDocumentPart.AddNewPart<DocumentSettingsPart>();
                settingsPart.Settings = new Settings();
            }

            if (!settingsPart.Settings.Elements<TrackRevisions>().Any())
            {
                settingsPart.Settings.AppendChild(new TrackRevisions());
            }
        }
    }*/

    // Was WORKING BEFORE Gemini fixes
    /*public class TrackChangesEngine
    {
        private readonly InlineDiffBuilder _diffBuilder;
        private int _revisionId = 1; // Generates required unique ID for track change tags

        public TrackChangesEngine()
        {
            _diffBuilder = new InlineDiffBuilder(new Differ());
        }

        public void ApplyChanges(string docxPath, DocumentModel original, DocumentModel edited, string author = "User")
        {
            using var doc = WordprocessingDocument.Open(docxPath, true);

            EnableTrackRevisions(doc);

            var body = doc.MainDocumentPart.Document.Body;
            var paragraphs = body.Elements<Paragraph>().ToList();

            foreach (var editedBlock in edited.Blocks.OfType<ParagraphBlock>())
            {
                var originalBlock = original.Blocks
                    .OfType<ParagraphBlock>()
                    .FirstOrDefault(b => b.Id == editedBlock.Id);

                if (originalBlock == null)
                    continue;

                if (Normalize(originalBlock.Text) == Normalize(editedBlock.Text))
                    continue;

                var paragraph = paragraphs.ElementAtOrDefault(editedBlock.ParagraphIndex);

                if (paragraph == null)
                    continue;

                ApplyParagraphDiff(paragraph, originalBlock.Text, editedBlock.Text, author);
            }

            doc.MainDocumentPart.Document.Save();
        }

        // =====================================================
        // 🔥 WORD-LEVEL DIFF
        // =====================================================
        private void ApplyParagraphDiff(Paragraph paragraph, string oldText, string newText, string author)
        {
            // 1. Properly clear old paragraph contents but preserve ParagraphProperties
            var elementsToRemove = paragraph.Elements().Where(e => !(e is ParagraphProperties)).ToList();
            foreach (var e in elementsToRemove)
            {
                e.Remove();
            }

            var oldTokens = Tokenize(oldText);
            var newTokens = Tokenize(newText);

            // 2. Trick DiffPlex by joining words with a newline (\n)
            // InlineDiffBuilder compares line-by-line. This forces word-by-word diffing.
            var diff = _diffBuilder.BuildDiffModel(
                string.Join("\n", oldTokens),
                string.Join("\n", newTokens)
            );

            var now = DateTime.UtcNow;

            // 3. Group consecutive identical modifications to produce cleaner OpenXML.
            var groupedChanges = new List<(ChangeType Type, string Text)>();
            foreach (var piece in diff.Lines)
            {
                if (string.IsNullOrEmpty(piece.Text))
                    continue;

                if (groupedChanges.Any() && groupedChanges.Last().Type == piece.Type)
                {
                    var last = groupedChanges.Last();
                    groupedChanges[groupedChanges.Count - 1] = (last.Type, last.Text + piece.Text);
                }
                else
                {
                    groupedChanges.Add((piece.Type, piece.Text));
                }
            }

            // 4. Append OpenXML Runs corresponding to the changes
            foreach (var group in groupedChanges)
            {
                switch (group.Type)
                {
                    case ChangeType.Unchanged:
                        paragraph.Append(CreateRun(group.Text));
                        break;

                    case ChangeType.Inserted:
                        paragraph.Append(CreateInsertedRun(group.Text, author, now));
                        break;

                    case ChangeType.Deleted:
                        paragraph.Append(CreateDeletedRun(group.Text, author, now));
                        break;
                }
            }
        }

        // =====================================================
        // 🔥 TOKENIZER
        // =====================================================
        private List<string> Tokenize(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return new List<string>();

            var tokens = new List<string>();
            var matches = Regex.Matches(text, @"\w+|[^\w\s]|[\s]+");

            foreach (Match match in matches)
            {
                // Optional Safety: Remove raw literal '\n' if any exist in text since 
                // we're utilizing it as the split delimiter. 
                tokens.Add(match.Value.Replace("\n", "").Replace("\r", ""));
            }

            return tokens;
        }

        private string Normalize(string text)
        {
            return Regex.Replace(text ?? "", @"\s+", " ").Trim();
        }

        // =====================================================
        // 🔧 RUN HELPERS
        // =====================================================

        private Run CreateRun(string text)
        {
            return new Run(new Text(text) { Space = SpaceProcessingModeValues.Preserve });
        }

        private InsertedRun CreateInsertedRun(string text, string author, DateTime date)
        {
            return new InsertedRun(
                new Run(
                    new Text(text) { Space = SpaceProcessingModeValues.Preserve }
                )
            )
            {
                Id = (_revisionId++).ToString(), // Required attribute by OpenXML specification!
                Author = author,
                Date = date
            };
        }

        private DeletedRun CreateDeletedRun(string text, string author, DateTime date)
        {
            return new DeletedRun(
                new Run(
                    new DeletedText(text) { Space = SpaceProcessingModeValues.Preserve }
                )
            )
            {
                Id = (_revisionId++).ToString(), // Required attribute by OpenXML specification!
                Author = author,
                Date = date
            };
        }

        // =====================================================
        // 🔥 ENABLE TRACK CHANGES
        // =====================================================
        private void EnableTrackRevisions(WordprocessingDocument doc)
        {
            var settingsPart = doc.MainDocumentPart.DocumentSettingsPart;

            if (settingsPart == null)
            {
                settingsPart = doc.MainDocumentPart.AddNewPart<DocumentSettingsPart>();
                settingsPart.Settings = new Settings();
            }

            if (!settingsPart.Settings.Elements<TrackRevisions>().Any())
            {
                settingsPart.Settings.AppendChild(new TrackRevisions());
            }
        }
    }*/
    
    public class TrackChangesEngine
    {
        private readonly TextDiffer _textDiffer;
        private int _revisionId = 1;

        // A unified representation for anything that behaves like a Paragraph in OpenXML
        private record DiffableUnit(string Id, string Text, int ParagraphIndex);

        public TrackChangesEngine()
        {
            _textDiffer = new TextDiffer();
        }

		// ==========================================
		// OVERLOAD 1: File Path Based (Your original)
		// ==========================================
		public void ApplyChanges(string docxPath, DocumentModel original, DocumentModel edited, string author = "User")
		{
			using var doc = WordprocessingDocument.Open(docxPath, true);
			ProcessDocumentChanges(doc, original, edited, author);
		}

		// ==========================================
		// OVERLOAD 2: Stream Based (For the Web Backend)
		// ==========================================
		public void ApplyChanges(Stream docxStream, DocumentModel original, DocumentModel edited, string author = "User")
		{
			// Note: The stream passed in must support Read, Write, and Seek (e.g., MemoryStream).
			using var doc = WordprocessingDocument.Open(docxStream, true);
			ProcessDocumentChanges(doc, original, edited, author);
		}

		// ==========================================
		// CORE LOGIC: Shared by both overloads
		// ==========================================
		private void ProcessDocumentChanges(WordprocessingDocument doc, DocumentModel original, DocumentModel edited, string author)
		{
			InitializeRevisionId(doc);
			EnableTrackRevisions(doc);

			var body = doc.MainDocumentPart.Document.Body;

			// This grabs EVERYTHING: Standard Paragraphs, Headings, AND List Items
			var paragraphs = body.Elements<Paragraph>().ToList();
			var now = DateTime.UtcNow;

			// Flatten the Document Models into standard diffable units
			var originalUnits = ExtractDiffableTextUnits(original);
			var editedUnits = ExtractDiffableTextUnits(edited);

			// 1. Process Edits & Insertions
			foreach (var editedUnit in editedUnits)
			{
				var paragraph = paragraphs.ElementAtOrDefault(editedUnit.ParagraphIndex);
				if (paragraph == null) continue;

				var originalUnit = originalUnits.FirstOrDefault(u => u.Id == editedUnit.Id);

				if (originalUnit == null)
				{
					// This is a brand new Paragraph or List Item
					ApplyFullParagraphState(paragraph, TextChangeType.Inserted, editedUnit.Text, author, now);
					continue;
				}

				if (TextDiffer.Normalize(originalUnit.Text) == TextDiffer.Normalize(editedUnit.Text))
					continue; // No changes

				// Perform word-level diff and apply style-aware changes
				var changes = _textDiffer.Diff(originalUnit.Text, editedUnit.Text);
				ApplyParagraphDiff(paragraph, changes, author, now);
			}

			// 2. Process Deletions
			foreach (var originalUnit in originalUnits)
			{
				if (!editedUnits.Any(u => u.Id == originalUnit.Id))
				{
					var paragraph = paragraphs.ElementAtOrDefault(originalUnit.ParagraphIndex);
					if (paragraph != null)
					{
						// Marks the entire Paragraph or List Item as deleted
						ApplyFullParagraphState(paragraph, TextChangeType.Deleted, originalUnit.Text, author, now);
					}
				}
			}

			// Save changes to the underlying stream/file
			doc.MainDocumentPart.Document.Save();
		}
		public void ApplyChanges_ORIGINAL(string docxPath, DocumentModel original, DocumentModel edited, string author = "User")
        {
            using var doc = WordprocessingDocument.Open(docxPath, true);

            InitializeRevisionId(doc);
            EnableTrackRevisions(doc);

            var body = doc.MainDocumentPart.Document.Body;

            // This grabs EVERYTHING: Standard Paragraphs, Headings, AND List Items
            var paragraphs = body.Elements<Paragraph>().ToList();
            var now = DateTime.UtcNow;

            // Flatten the Document Models into standard diffable units
            var originalUnits = ExtractDiffableTextUnits(original);
            var editedUnits = ExtractDiffableTextUnits(edited);

            // 1. Process Edits & Insertions
            foreach (var editedUnit in editedUnits)
            {
                var paragraph = paragraphs.ElementAtOrDefault(editedUnit.ParagraphIndex);
                if (paragraph == null) continue;

                var originalUnit = originalUnits.FirstOrDefault(u => u.Id == editedUnit.Id);

                if (originalUnit == null)
                {
                    // This is a brand new Paragraph or List Item
                    ApplyFullParagraphState(paragraph, TextChangeType.Inserted, editedUnit.Text, author, now);
                    continue;
                }

                if (TextDiffer.Normalize(originalUnit.Text) == TextDiffer.Normalize(editedUnit.Text))
                    continue; // No changes

                // Perform word-level diff and apply style-aware changes
                var changes = _textDiffer.Diff(originalUnit.Text, editedUnit.Text);
                ApplyParagraphDiff(paragraph, changes, author, now);
            }

            // 2. Process Deletions
            foreach (var originalUnit in originalUnits)
            {
                if (!editedUnits.Any(u => u.Id == originalUnit.Id))
                {
                    var paragraph = paragraphs.ElementAtOrDefault(originalUnit.ParagraphIndex);
                    if (paragraph != null)
                    {
                        // Marks the entire Paragraph or List Item as deleted
                        ApplyFullParagraphState(paragraph, TextChangeType.Deleted, originalUnit.Text, author, now);
                    }
                }
            }

            doc.MainDocumentPart.Document.Save();
        }

        // =====================================================
        // 🔥 NEW: UNIFIED BLOCK EXTRACTOR
        // =====================================================
        private List<DiffableUnit> ExtractDiffableTextUnits(DocumentModel model)
        {
            var units = new List<DiffableUnit>();

            foreach (var block in model.Blocks)
            {
                switch (block)
                {
                    case ParagraphBlock pb:
                        units.Add(new DiffableUnit(pb.Id, pb.Text, pb.ParagraphIndex));
                        break;

                    case ListBlock lb:
                        // Extract every item in the list as its own diffable paragraph
                        foreach (var item in lb.Items)
                        {
                            units.Add(new DiffableUnit(item.Id, item.Text, item.ParagraphIndex));
                        }
                        break;

                        // Note: If you add ParagraphIndex to HeadingBlock in the future, 
                        // you can support diffing Headings right here like this:
                        // case HeadingBlock hb:
                        //     units.Add(new DiffableUnit(hb.Id, hb.Text, hb.ParagraphIndex));
                        //     break;
                }
            }

            return units;
        }

        // =====================================================
        // CORE OPENXML MANIPULATION (PRESERVES LIST STYLING)
        // =====================================================
        private void ApplyParagraphDiff(Paragraph paragraph, List<TextChange> changes, string author, DateTime now)
        {
            var charFormats = ExtractCharacterFormats(paragraph);
            ClearTextRunsOnly(paragraph);

            int oldCharIndex = 0;

            foreach (var change in changes)
            {
                if (string.IsNullOrEmpty(change.Text)) continue;

                if (change.Type == TextChangeType.Inserted)
                {
                    RunProperties props = null;
                    if (oldCharIndex > 0 && oldCharIndex - 1 < charFormats.Count) props = charFormats[oldCharIndex - 1];
                    else if (charFormats.Count > 0) props = charFormats[0];

                    paragraph.Append(CreateInsertedRun(change.Text, author, now, props));
                }
                else
                {
                    string currentChunk = "";
                    RunProperties currentProps = oldCharIndex < charFormats.Count ? charFormats[oldCharIndex] : null;

                    for (int i = 0; i < change.Text.Length; i++)
                    {
                        RunProperties charProp = oldCharIndex < charFormats.Count ? charFormats[oldCharIndex] : null;
                        bool propsChanged = (currentProps?.OuterXml ?? "") != (charProp?.OuterXml ?? "");

                        if (propsChanged && currentChunk.Length > 0)
                        {
                            AppendRun(paragraph, currentChunk, currentProps, change.Type, author, now);
                            currentChunk = "";
                            currentProps = charProp;
                        }

                        currentChunk += change.Text[i];
                        oldCharIndex++;
                    }

                    if (currentChunk.Length > 0)
                    {
                        AppendRun(paragraph, currentChunk, currentProps, change.Type, author, now);
                    }
                }
            }
        }

        private void AppendRun(Paragraph paragraph, string text, RunProperties props, TextChangeType type, string author, DateTime now)
        {
            if (type == TextChangeType.Unchanged) paragraph.Append(CreateRun(text, props));
            else paragraph.Append(CreateDeletedRun(text, author, now, props));
        }

        private void ApplyFullParagraphState(Paragraph paragraph, TextChangeType type, string text, string author, DateTime now)
        {
            var charFormats = ExtractCharacterFormats(paragraph);
            var baseFormat = charFormats.Count > 0 ? charFormats[0] : null;

            ClearTextRunsOnly(paragraph);

            if (type == TextChangeType.Inserted)
                paragraph.Append(CreateInsertedRun(text, author, now, baseFormat));
            else if (type == TextChangeType.Deleted)
                paragraph.Append(CreateDeletedRun(text, author, now, baseFormat));
        }

        // =====================================================
        // HELPERS & STYLE EXTRACTION
        // =====================================================

        private List<RunProperties> ExtractCharacterFormats(Paragraph paragraph)
        {
            var formats = new List<RunProperties>();
            foreach (var element in paragraph.Elements())
            {
                if (element is Run run)
                {
                    var props = run.RunProperties != null ? (RunProperties)run.RunProperties.CloneNode(true) : null;
                    for (int i = 0; i < run.InnerText.Length; i++) formats.Add(props);
                }
                else if (element is OpenXmlCompositeElement composite)
                {
                    foreach (var innerRun in composite.Descendants<Run>())
                    {
                        var props = innerRun.RunProperties != null ? (RunProperties)innerRun.RunProperties.CloneNode(true) : null;
                        for (int i = 0; i < innerRun.InnerText.Length; i++) formats.Add(props);
                    }
                }
            }
            return formats;
        }

        private void ClearTextRunsOnly(Paragraph paragraph)
        {
            var elementsToRemove = paragraph.Elements()
                .Where(e => e is Run || e is InsertedRun || e is DeletedRun)
                .ToList();

            foreach (var e in elementsToRemove) e.Remove();
        }

        private void InitializeRevisionId(WordprocessingDocument doc)
        {
            var existingRevisions = doc.MainDocumentPart.Document.Descendants<TrackChangeType>();
            int maxId = existingRevisions
                .Select(r => int.TryParse(r.Id?.Value, out int id) ? id : 0)
                .DefaultIfEmpty(0).Max();

            _revisionId = maxId + 1;
        }

        private Run CreateRun(string text, RunProperties properties = null)
        {
            var run = new Run(new Text(text) { Space = SpaceProcessingModeValues.Preserve });
            if (properties != null) run.RunProperties = (RunProperties)properties.CloneNode(true);
            return run;
        }

        private InsertedRun CreateInsertedRun(string text, string author, DateTime date, RunProperties properties = null)
        {
            var run = new Run(new Text(text) { Space = SpaceProcessingModeValues.Preserve });
            if (properties != null) run.RunProperties = (RunProperties)properties.CloneNode(true);
            return new InsertedRun(run) { Id = (_revisionId++).ToString(), Author = author, Date = date };
        }

        private DeletedRun CreateDeletedRun(string text, string author, DateTime date, RunProperties properties = null)
        {
            var run = new Run(new DeletedText(text) { Space = SpaceProcessingModeValues.Preserve });
            if (properties != null) run.RunProperties = (RunProperties)properties.CloneNode(true);
            return new DeletedRun(run) { Id = (_revisionId++).ToString(), Author = author, Date = date };
        }

        private void EnableTrackRevisions(WordprocessingDocument doc)
        {
            var settingsPart = doc.MainDocumentPart.DocumentSettingsPart ?? doc.MainDocumentPart.AddNewPart<DocumentSettingsPart>();
            if (settingsPart.Settings == null) settingsPart.Settings = new Settings();

            if (!settingsPart.Settings.Elements<TrackRevisions>().Any())
            {
                settingsPart.Settings.AppendChild(new TrackRevisions());
            }
        }
    }
}

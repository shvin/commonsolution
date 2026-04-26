using CS.Base.Domain.OpenXML;
using CS.Base.Interfaces.OpenXML;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace CS.Infra.OpenXML
{
    public class OpenXmlDocumentExporter : IDocumentExporter
    {
        // Random generator for Track Change IDs (Word needs unique integers)
        private readonly Random _random = new Random();

        public void Export(string originalFilePath, List<DocumentNode> nodes, string outputPath)
        {
            File.Copy(originalFilePath, outputPath, true);

            using var wordDoc = WordprocessingDocument.Open(outputPath, true);

            // 1. Get or Create the Body
            var body = wordDoc.MainDocumentPart?.Document?.Body
                ?? throw new InvalidOperationException("Document body not found.");

            // 2. Enable Track Changes in Settings
            EnableTrackChanges(wordDoc);

            // 3. Clear existing body content
            body.RemoveAllChildren();

            // 4. Flatten and Sort Nodes
            var flatNodes = Flatten(nodes).OrderBy(n => n.OrderIndex).ToList();

            foreach (var node in flatNodes)
            {
                // --- A. Handle Heading ---
                if (node.HeadingElement != null)
                {
                    body.Append(node.HeadingElement.CloneNode(true));
                }
                else if (!string.IsNullOrWhiteSpace(node.HeadingText) && node.Level > 0)
                {
                    // Fallback if we have a title but no original element
                    body.Append(CreateSimpleParagraph(node.HeadingText, isBold: true));
                }

                // --- B. Handle Content (Redlining Logic) ---
                if (!node.IsModified)
                {
                    // NO CHANGES: Keep original formatting/tables
                    foreach (var element in node.ContentElements)
                    {
                        body.Append(element.CloneNode(true));
                    }
                }
                else
                {
                    // CHANGES DETECTED: Generate Redline
                    // This creates a paragraph showing [Strikethrough Old] followed by [Underlined New]
                    var redlineParagraph = CreateRedlineParagraph(node.OriginalBodyText, node.BodyText);
                    body.Append(redlineParagraph);
                }
            }

            wordDoc.MainDocumentPart.Document.Save();
        }

        private void EnableTrackChanges(WordprocessingDocument wordDoc)
        {
            // 1. Get or Create the DocumentSettingsPart
            var settingsPart = wordDoc.MainDocumentPart.DocumentSettingsPart;
            if (settingsPart == null)
            {
                settingsPart = wordDoc.MainDocumentPart.AddNewPart<DocumentSettingsPart>();
            }

            // 2. Get or Create the root Settings element
            if (settingsPart.Settings == null)
            {
                settingsPart.Settings = new Settings();
            }

            // 3. Enable Track Revisions
            // FIX: Use Elements<T>() to check existence and AppendChild() to add it.
            // The mere presence of the <w:trackRevisions/> element turns on Track Changes.
            if (settingsPart.Settings.Elements<TrackRevisions>().FirstOrDefault() == null)
            {
                settingsPart.Settings.AppendChild(new TrackRevisions());
            }

            settingsPart.Settings.Save();
        }

        private Paragraph CreateRedlineParagraph(string oldText, string newText)
        {
            var p = new Paragraph();

            // --- 1. DELETION (<w:del>) ---
            // Shows as red text with strikethrough in Word
            if (!string.IsNullOrWhiteSpace(oldText))
            {
                var deletedRun = new DeletedRun
                {
                    Id = GenerateId(),
                    Author = "Original Document",
                    Date = DateTime.Now
                };

                var run = new Run();
                // Important: Deletions use <w:delText>, not standard <w:t>
                var delText = new DeletedText(oldText) { Space = SpaceProcessingModeValues.Preserve };

                run.Append(delText);
                deletedRun.Append(run);
                p.Append(deletedRun);
            }

            // Add a small space between deletion and insertion so they don't mash together
            // p.Append(new Run(new Text(" ") { Space = SpaceProcessingModeValues.Preserve }));

            // --- 2. INSERTION (<w:ins>) ---
            // Shows as colored text (usually blue/green) with underline
            if (!string.IsNullOrWhiteSpace(newText))
            {
                var insertedRun = new InsertedRun
                {
                    Id = GenerateId(),
                    Author = "AI Assistant",
                    Date = DateTime.Now
                };

                var run = new Run();
                var text = new Text(newText) { Space = SpaceProcessingModeValues.Preserve };

                run.Append(text);
                insertedRun.Append(run);
                p.Append(insertedRun);
            }

            return p;
        }

        private Paragraph CreateSimpleParagraph(string text, bool isBold)
        {
            var runProp = new RunProperties();
            if (isBold) runProp.Append(new Bold());

            var run = new Run();
            run.Append(runProp);
            run.Append(new Text(text) { Space = SpaceProcessingModeValues.Preserve });

            return new Paragraph(run);
        }

        private List<DocumentNode> Flatten(List<DocumentNode> nodes)
        {
            var result = new List<DocumentNode>();
            foreach (var node in nodes)
            {
                result.Add(node);
                if (node.Children != null) result.AddRange(Flatten(node.Children));
            }
            return result;
        }

        private string GenerateId()
        {
            // IDs must be unique integers (as strings)
            return _random.Next(0, int.MaxValue).ToString();
        }
    }
}
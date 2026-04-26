using CS.Base.Domain.MicrosoftDocument;
using CS.Base.Domain.MicrosoftDocument.Word;
using CS.Base.Interfaces.MicrosoftDocument;
using CS.Base.Interfaces.OpenXML;
using DiffPlex;
using LegalCoPilot.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace CS.Infra.MicrosoftDocument.Services
{
	public class DocumentService : IDocumentService
	{
		private readonly TrackChangesEngine _trackChangesEngine;
		private readonly IDocumentParser _documentParser;
		public DocumentService(IDocumentParser documentParser, TrackChangesEngine trackChangesEngine)
		{
			// Or inject these via constructor if they have their own dependencies
			_documentParser = documentParser;
			_trackChangesEngine = trackChangesEngine;
		}
		public DocxAnalysisResult AnalyzeDocxFast(Stream docxStream)
		{
			throw new NotImplementedException();
		}

		
		public byte[] GenerateTrackedDocument(Stream originalDocxStream, List<DocumentTreeNodeVm> updatedFrontendClauses, string authorName)
		{
			// STEP 0: Copy to writable stream
			using var workingStream = new MemoryStream();
			originalDocxStream.CopyTo(workingStream);
			workingStream.Position = 0;

			// 1. Parse the Original Document
			var originalDocument = _documentParser.ParseDocumentStream(workingStream, "");

			// Reset again because parser likely consumed it
			workingStream.Position = 0;

			// 2. Clone it
			var editedDocument = CloneDocument(originalDocument);

			// 3. Apply the changes from your updated JSON to the editedDocument blocks
			ApplyJsonChangesToDocument(editedDocument, updatedFrontendClauses);

			// 4. Apply Track Changes ON THE WRITABLE STREAM
			_trackChangesEngine.ApplyChanges(
				workingStream,
				originalDocument,
				editedDocument,
				authorName);

			// 5. Return bytes
			return workingStream.ToArray();
		}
		private void ApplyJsonChangesToDocument(DocumentModel editedDoc, List<DocumentTreeNodeVm> jsonNodes)
		{
			// Flatten the frontend JSON tree so we can quickly look up edited text by ParagraphIndex (or NodeId)
			//var flatJsonDict = FlattenJsonTree(jsonNodes).ToDictionary(n => n.ParagraphIndex, n => n);
			var flatJsonDict = FlattenJsonTree(jsonNodes)
	.Where(n => n.ParagraphIndex >= 0)
	.GroupBy(n => n.ParagraphIndex)
	.ToDictionary(g => g.Key, g => g.Last());

			// Traverse the parsed document blocks and update the text if it was changed in the JSON
			foreach (var block in editedDoc.Blocks)
			{
				if (block is ParagraphBlock pb && flatJsonDict.TryGetValue(pb.ParagraphIndex, out var updatedPara))
				{
					pb.Text = updatedPara.FullText;
				}
				else if (block is ListBlock lb)
				{
					foreach (var item in lb.Items)
					{
						if (flatJsonDict.TryGetValue(item.ParagraphIndex, out var updatedItem))
						{
							item.Text = updatedItem.FullText;
						}
					}
				}
				// Add handling for HeadingBlock if users are allowed to edit heading text
			}
		}

		private List<DocumentTreeNodeVm> FlattenJsonTree(List<DocumentTreeNodeVm> nodes)
		{
			var list = new List<DocumentTreeNodeVm>();
			foreach (var node in nodes)
			{
				list.Add(node);
				if (node.Children != null && node.Children.Any())
				{
					list.AddRange(FlattenJsonTree(node.Children));
				}
			}
			return list;
		}

		private static DocumentModel CloneDocument(DocumentModel doc)
		{
			var json = JsonSerializer.Serialize(doc);
			return JsonSerializer.Deserialize<DocumentModel>(json);
		}
	}
}

using CS.Base.Domain.DocumentAI;
using CS.Base.Interfaces.DocumentAI;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.MicrosoftDocument
{
    public class DocServices : IMicrosoftDocumentService
    {
        public DocxAnalysisResult AnalyzeDocxFast(Stream docxStream)
        {
            // OpenXML requires seekable stream (same idea as PDF)
            if (!docxStream.CanSeek)
            {
                var mem = new MemoryStream();
                docxStream.CopyTo(mem);
                mem.Position = 0;
                docxStream = mem;
            }

            using var wordDoc = WordprocessingDocument.Open(docxStream, false);

            var body = wordDoc.MainDocumentPart?.Document?.Body;
            if (body == null)
                return new DocxAnalysisResult();

            int totalBlocks = 0;
            int textBlocks = 0;
            int emptyBlocks = 0;
            int tableCount = 0;

            foreach (var element in body.Elements())
            {
                switch (element)
                {
                    case Paragraph para:
                        totalBlocks++;

                        // Fast text check (equivalent to PageHasTextFast)
                        if (!string.IsNullOrWhiteSpace(para.InnerText))
                            textBlocks++;
                        else
                            emptyBlocks++;

                        break;

                    case Table:
                        totalBlocks++;
                        tableCount++;

                        // Tables almost always contain meaningful content
                        textBlocks++;

                        break;
                }
            }

            return new DocxAnalysisResult
            {
                TotalBlocks = totalBlocks,
                TextBlocks = textBlocks,
                EmptyBlocks = emptyBlocks,
                TableCount = tableCount
            };
        }
    }
}

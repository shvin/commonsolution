using iText.Kernel.Pdf;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.PDF.Helpers
{
    public static class PdfStreamHelper
    {
        public static PdfDocument ReadPdfSafely(Stream originalStream, out PdfReader reader)
        {
            if (originalStream == null)
                throw new ArgumentNullException(nameof(originalStream));

            if (!originalStream.CanSeek)
            {
                var ms = new MemoryStream();
                originalStream.CopyTo(ms);
                ms.Seek(0, SeekOrigin.Begin);
                originalStream = ms;
            }
            else
            {
                originalStream.Seek(0, SeekOrigin.Begin);
            }

            reader = new PdfReader(originalStream);
            return new PdfDocument(reader);
        }
    }
}

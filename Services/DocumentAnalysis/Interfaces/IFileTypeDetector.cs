using CS.Base.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace DocumentAnalysis.Interfaces
{
    public interface IFileTypeDetector
    {
        /// <summary>
        /// Detects the document type from the file extension or content signature.
        /// </summary>
        DocumentType Detect(string fileName, string? contentType = null);

        /// <summary>
        /// Returns true if the file represents an image (jpg, jpeg, png, tiff).
        /// </summary>
        bool IsImage(string fileName);

        /// <summary>
        /// Returns true if the file represents a PDF document.
        /// </summary>
        bool IsPdf(string fileName);

        /// <summary>
        /// Returns true if the file represents a Word document (.doc or .docx).
        /// </summary>
        bool IsWord(string fileName);

        /// <summary>
        /// Returns true if the file type is supported by the pipeline.
        /// </summary>
        bool IsSupported(string fileName);
    }
}

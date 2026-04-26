using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Enums
{
    public enum DocumentType
    {
        Unknown = 0,

        // PDF formats
        Pdf = 1,

        // Microsoft Word formats
        Word = 2,      // .doc or .docx

        // Image-based formats
        Image = 3,     // jpg, jpeg, png, tiff, bmp, webp

        // Plain text
        Text = 4,      // .txt

        // Spreadsheets (optional but common)
        Excel = 5,     // .xls or .xlsx

        // PowerPoint (optional)
        PowerPoint = 6, // .ppt or .pptx

        // Email formats (optional)
        Email = 7       // .eml, .msg
    }
}

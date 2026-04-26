using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CS.Base.Enums;

namespace CS.Base.Helpers.AzureStorage
{
    public static class DocumentFormatMapper
    {
        public static DocumentContentFormat FromContentType(string contentType)
        {
            return contentType.ToLower() switch
            {
                "application/pdf" => DocumentContentFormat.Pdf,
                "application/vnd.openxmlformats-officedocument.wordprocessingml.document" => DocumentContentFormat.Docx,
                "image/png" => DocumentContentFormat.Png,
                "image/jpeg" => DocumentContentFormat.Jpeg,
                _ => DocumentContentFormat.Unknown
            };
        }
    }
}

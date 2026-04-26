using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Enums
{
    public enum DocumentProcessingStatus
    {
        Uploaded,
        Parsing,
        Parsed,
        Indexing,
        Indexed,
        Failed,
        Archived
    }
}

using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Enums
{
    public enum LimitType
    {
        FileCount,     // Number of files allowed (e.g., 3 files per day)
        FileSizeMB,    // Total or per-file size in MB
        ItemCount,     // Number of inventory items allowed (e.g., 50 items)
        APIRequests,   // Number of API calls allowed
        MinutesUsed,   // Number of minutes used (e.g., for audio transcription)
        StorageQuotaMB,// Total storage space used
        ConcurrentTasks, // Number of simultaneous operations allowed
        Custom         // For any special or future-defined limits
    }
}
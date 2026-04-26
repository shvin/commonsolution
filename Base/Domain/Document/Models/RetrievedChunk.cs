using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.DocumentAI.Models
{
    public class RetrievedChunk
    {
        public string ClaimId { get; set; }     // Logical doc grouping
        public string FileName { get; set; }    // PDF file name
        public int PageNumber { get; set; }
        public string Text { get; set; }
        public double Score { get; set; }
    }
}

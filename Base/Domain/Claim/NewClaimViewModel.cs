using CS.Base.Domain.Case;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.Claim
{
    public class NewClaimViewModel
    {
        [Required]
        [Display(Name = "Claim Number")]
        public string ClaimNumber { get; set; } // Provided by carrier

        /*[Required]*/
        [Display(Name = "Date Received")]
        [DataType(DataType.Date)]
        public DateTime? DateReceived { get; set; } // Date TPA got the email

        /*[Required]*/
        [Display(Name = "Assigned Adjuster")]
        public string? AssignedAdjuster { get; set; }

        /*[Required]*/
        [Display(Name = "Loss Location")]
        public string? LossAddress { get; set; }

        [Display(Name = "Loss Type")]
        public string? LossType { get; set; } // e.g., Fire, Water, Wind

        [Required]
        [Display(Name = "Insured Name")]
        public string InsuredName { get; set; }

        public List<AttachmentDto> Attachments { get; set; } = new List<AttachmentDto>();
    }
}

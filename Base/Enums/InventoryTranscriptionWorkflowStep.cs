using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Domain.Enums
{
    public enum InventoryTranscriptionWorkflowStep
    {
        [Display(Name = "Audio-2-Text")]
        Audio2Text = 1,

        [Display(Name = "Text-2-FormattedLines")]
        Text2FormattedLines = 2,

        [Display(Name = "FormattedLines-2-LinesJson")]
        FormattedLines2LinesJson = 3,

        [Display(Name = "LinesJson-2-InventoryJson")]
        LinesJson2InventoryJson = 4
    }
}

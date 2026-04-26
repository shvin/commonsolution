using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Domain.Enums
{
    public enum ChatType
    {
        [Display(Name = "Inventory-AudioText-ItemLines")]
        Inventory_AudioText_ItemLines = 1,

        [Display(Name = "Inventory-ItemLines-LinesJson")]
        Inventory_ItemLines_LinesJson = 2,

        [Display(Name = "Inventory-AudioText-LinesHtml")]
        Inventory_AudioText_LinesHtml = 3,

        [Display(Name = "Inventory-LinesJson-InventoryJson")]
        Inventory_LinesJson_InventoryJson = 3
    }
}
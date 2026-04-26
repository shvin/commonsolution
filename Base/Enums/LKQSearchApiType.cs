using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Domain.Enums
{
    public enum LKQSearchApiType
    {
        [Display(Name = "SerpApi")]
        SerpApi = 1,

        [Display(Name = "AmazonBusinessApi")]
        AmazonBusinessApi = 2
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace CS.Base.Common
{
    public class DateField
    {
        [JsonPropertyName("value")]
        public DateTime? Value { get; set; }

        [JsonPropertyName("notes")]
        public string Notes { get; set; }
    }
}

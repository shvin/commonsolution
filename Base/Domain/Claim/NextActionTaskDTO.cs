using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace CS.Base.Domain.Claim
{
    public class NextActionTaskDto
    {
        [JsonPropertyName("TaskId")]
        public string TaskId { get; set; }

        [JsonPropertyName("Title")]
        public string Title { get; set; }

        [JsonPropertyName("Description")]
        public string Description { get; set; }

        [JsonPropertyName("Notes")]
        public string Notes { get; set; }

        [JsonPropertyName("AssignedTo")]
        public string AssignedTo { get; set; }

        [JsonPropertyName("Role")]
        public string Role { get; set; }

        [JsonPropertyName("ConfidenceScore")]
        public double ConfidenceScore { get; set; }

        [JsonPropertyName("Action")]
        public string Action { get; set; } = "Add";
    }
}

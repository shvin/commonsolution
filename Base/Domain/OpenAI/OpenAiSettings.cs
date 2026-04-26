using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Settings
{
    public class OpenAISettings
    {
        public string ApiKey { get; set; }
        public string AssistantId { get; set; }
        public string BaseUrl { get; set; } = "https://api.openai.com/v1/";
    }
}

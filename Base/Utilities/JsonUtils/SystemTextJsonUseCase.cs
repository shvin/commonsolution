using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace CS.Base.Utilities.JsonUtils
{
    /* Ref:
     * https://code-maze.com/csharp-how-to-ensure-a-string-is-valid-json/#:~:text=Ensure%20Valid%20JSON%20String%20using%20JObject.&text=Parse()%20method%20from%20the,string%20is%20not%20valid%20JSON.
     */
    public class SystemTextJsonUseCase : IJsonValidator
    {
        public bool IsValid(string jsonString)
        {
            try
            {
                JsonDocument.Parse(jsonString);

                return true;
            }
            catch (JsonException)
            {
                return false;
            }
        }
    }
}

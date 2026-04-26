using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Utilities
{
    public static class SnippetHelper
    {
        /// <summary>
        /// Generates a snippet that includes the start and end parts of a string, separated by an ellipsis (...).
        /// Ensures the snippet fits within the specified maximum length.
        /// </summary>
        /// <param name="text">The original text.</param>
        /// <param name="maxLength">The maximum allowed length of the snippet, including the ellipsis.</param>
        /// <returns>A snippet of the text with the start and end parts and ellipsis in the middle.</returns>
        public static string GetSnippetWithStartAndEnd(string text, int maxLength = 100)
        {
            if (string.IsNullOrEmpty(text) || text.Length <= maxLength)
            {
                return text;
            }

            const string ellipsis = "...";

            if (maxLength <= ellipsis.Length)
            {
                // Not enough space to add any text around the ellipsis
                return ellipsis;
            }

            int partLength = (maxLength - ellipsis.Length) / 2;

            string startPart = text.Substring(0, partLength);
            string endPart = text.Substring(text.Length - partLength);

            return $"{startPart}{ellipsis}{endPart}";
        }
    }
}

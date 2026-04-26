using CS.Services.DocumentAI.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.DocumentAI.Helper
{
    public static class DocumentChatTitleHelper
    {
        private const string DefaultTitle = "New Document Chat";

        public static void UpdateFromQuestionIfDefault(
            DocumentChatEntity chat,
            string question)
        {
            if (chat == null)
                return;

            if (!string.Equals(chat.Title, DefaultTitle, StringComparison.OrdinalIgnoreCase))
                return;

            if (string.IsNullOrWhiteSpace(question))
                return;

            chat.Title = FromQuestion(question);
        }

        private static string FromQuestion(string question)
        {
            var clean = question.Trim();

            return clean.Length <= 60
                ? clean
                : clean.Substring(0, 60) + "...";
        }
    }
}

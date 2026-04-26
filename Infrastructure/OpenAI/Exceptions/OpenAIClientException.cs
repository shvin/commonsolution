using CS.Base.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Infra.OpenAI.Exceptions
{
    public class OpenAIClientException : Exception
    {
        public OpenAIErrorKind ErrorKind { get; }
        public int? HttpStatusCode { get; }
        public string? OpenAIErrorCode { get; }

        public OpenAIClientException(
            string message,
            OpenAIErrorKind errorKind = OpenAIErrorKind.Unknown,
            int? httpStatusCode = null,
            string? openAIErrorCode = null,
            Exception? inner = null)
            : base(message, inner)
        {
            ErrorKind = errorKind;
            HttpStatusCode = httpStatusCode;
            OpenAIErrorCode = openAIErrorCode;
        }

        // 🔒 backward compatibility
        public OpenAIClientException(string message) : this(message, OpenAIErrorKind.Unknown) { }
        public OpenAIClientException(string message, Exception inner)
            : this(message, OpenAIErrorKind.Unknown, null, null, inner) { }
    }
}

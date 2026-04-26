using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Common
{
    public class SqlServiceResult<T>
    {
        public bool IsSuccess { get; init; }
        public T? Value { get; init; }
        public string? ErrorMessage { get; init; }
        public string? Message { get; init; } // e.g., "Already exists", "Created", etc.
        public string? StatusCode { get; init; } // e.g., "OK", "AlreadyExists", "Error"

        public static SqlServiceResult<T> Success(T value, string? message = null, string? statusCode = "OK")
            => new()
            {
                IsSuccess = true,
                Value = value,
                Message = message,
                StatusCode = statusCode
            };

        public static SqlServiceResult<T> Failure(string errorMessage, string? statusCode = "Error")
            => new()
            {
                IsSuccess = false,
                ErrorMessage = errorMessage,
                StatusCode = statusCode
            };
    }
}

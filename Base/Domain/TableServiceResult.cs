using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain
{
    public class TableServiceResult<T>
    {
        public bool Success { get; set; }
        public T? Data { get; set; }
        public string? Message { get; set; }
        public string? StatusCode { get; set; }

        public static TableServiceResult<T> Ok(T data, string? message = null, string? statusCode = null)
            => new() { Success = true, Data = data, Message = message, StatusCode = statusCode };

        public static TableServiceResult<T> Fail(string message, string? statusCode = null)
            => new() { Success = false, Message = message, StatusCode = statusCode };
    }
}

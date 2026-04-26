using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Enums
{
    public enum OpenAIErrorKind
    {
        Unknown = 0,
        TokenLimitExceeded,
        RateLimitExceeded,
        InvalidRequest,
        Unauthorized,
        ServiceUnavailable,
        Timeout
    }
}

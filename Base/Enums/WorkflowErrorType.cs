using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Enums
{
    public enum WorkflowErrorType
    {
        None = 0,
        ValidationError = 1,
        ConfigurationError = 2,
        DeserializationError = 3,
        InfrastructureError = 4
    }
}

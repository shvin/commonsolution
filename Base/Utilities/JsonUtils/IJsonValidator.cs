using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Utilities.JsonUtils
{
    public interface IJsonValidator
    {
        bool IsValid(string jsonString);
    }
}

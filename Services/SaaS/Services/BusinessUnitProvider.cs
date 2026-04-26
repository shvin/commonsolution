using CS.Base.Interfaces.SaaS;
using CS.Services.SaaS.Interfaces;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.SaaS.Services
{
    public class BusinessUnitProvider : IBusinessUnitProvider
    {
        private readonly string _currentBU;
        public BusinessUnitProvider(IConfiguration config)
        {
            _currentBU = config["BusinessUnit"] ?? "Unknown";
        }

        public string GetCurrentBusinessUnit() => _currentBU;
    }
}

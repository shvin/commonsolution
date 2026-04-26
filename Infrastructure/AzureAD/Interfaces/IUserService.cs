using CS.Base.Entities.Infrastructure.AzureAD;
using Microsoft.Graph.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Infra.AzureAD.Interfaces
{
    public interface IUserService
    {
        Task<GraphUserResult> CreateUserAsync(CreateUserRequest request);
    }
}

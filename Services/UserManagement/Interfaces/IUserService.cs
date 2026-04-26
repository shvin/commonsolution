using CS.Base.Domain;
using CS.Base.Domain.UserMgmt;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace UserManagement.Interfaces
{
    public interface IUserService
    {
        Task<ServiceResult<UserDto>> GetUserAsync(string userId);
        Task<ServiceResult<UserDto>> UpdateUserNameAsync(string userId, string givenName, string familyName);
    }
}

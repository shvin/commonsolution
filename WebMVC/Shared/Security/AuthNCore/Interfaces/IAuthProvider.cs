using CS.WebMVC.Shared.AuthNCore.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.WebMVC.Shared.AuthNCore.Interfaces
{
    public interface IAuthProvider
    {
        string Name { get; }

        Task<AuthUser?> GetUserAsync(string userId);

        //Task<AuthUser> CreateUserAsync(CreateUserRequest request);

        //Task DeleteUserAsync(string userId);

        Task<string> GetLoginUrlAsync(string returnUrl);

        Task LogoutAsync(string userId);
    }
}

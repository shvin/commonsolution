using CS.Base.Domain.UserMgmt;
using CS.Base.Settings;
using CS.Infra.Auth0.Clients;
using CS.Infra.Auth0.Interfaces;
using CS.WebMVC.Shared.AuthNCore.Interfaces;
using CS.WebMVC.Shared.AuthNCore.Models;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace CS.WebMVC.Shared.AuthNAuth0
{
    public class Auth0Provider : IAuthProvider
    {
        private readonly IAuth0UserClient _userClient;
        private readonly Auth0Settings _settings;

        public string Name => "Auth0";

        public Auth0Provider(IAuth0UserClient userClient, IOptions<Auth0Settings> settings)
        {
            _userClient = userClient;
            _settings = settings.Value;
        }

        public async Task<AuthUser?> GetUserAsync(string userId)
        {
            var userJson = await _userClient.GetUserAsync(userId);

            var userDto = 
                JsonSerializer.Deserialize<UserDto>(
                    userJson, 
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            if (userDto == null)
                return null;

            return new AuthUser
            {
                Id = userDto.UserId,
                Email = userDto.Email,
                Name = userDto.GivenName
            };
        }

        /*public async Task<AuthUser> CreateUserAsync(CreateUserRequest request)
        {
            var user = await _userClient.CreateUserAsync(request);

            return new AuthUser
            {
                Id = user.UserId,
                Email = user.Email,
                Name = user.Name
            };
        }*/

        /*public Task DeleteUserAsync(string userId)
            => _userClient.DeleteUserAsync(userId);*/

        public Task<string> GetLoginUrlAsync(string returnUrl)
        {
            var url = $"{_settings.Domain}/authorize?client_id={_settings.ClientId}&redirect_uri={returnUrl}";
            return Task.FromResult(url);
        }

        public Task LogoutAsync(string userId)
        {
            return Task.CompletedTask;
        }
    }
}

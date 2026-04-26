using CS.Infra.Auth0.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UserManagement.Interfaces;
using Microsoft.Extensions.Logging;
using CS.Base.Domain;
using System.Text.Json;
using CS.Base.Domain.UserMgmt;

namespace UserManagement.Services
{
    public class UserService: IUserService
    {
        private readonly IAuth0UserClient _auth0UserClient;
        private readonly ILogger<UserService> _logger;

        public UserService(IAuth0UserClient auth0UserClient, ILogger<UserService> logger)
        {
            _auth0UserClient = auth0UserClient;
            _logger = logger;
        }

        public async Task<ServiceResult<UserDto>> GetUserAsync(string userId)
        {
            try
            {
                _logger.LogInformation("Fetching Auth0 user: {UserId}", userId);
                string json = await _auth0UserClient.GetUserAsync(userId);
                var dto = JsonSerializer.Deserialize<UserDto>(json,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                return ServiceResult<UserDto>.Ok(dto!);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching Auth0 user {UserId}", userId);
                return ServiceResult<UserDto>.Fail("Auth0.GetUserFailed", ex.Message);
            }
        }

        public async Task<ServiceResult<UserDto>> UpdateUserNameAsync(string userId, string givenName, string familyName)
        {
            try
            {
                var payload = new
                {
                    given_name = givenName,
                    family_name = familyName
                };

                _logger.LogInformation("Updating Auth0 user {UserId} -> {Given} {Family}", userId, givenName, familyName);
                string json = await _auth0UserClient.UpdateUserAsync(userId, payload);
                var dto = JsonSerializer.Deserialize<UserDto>(json,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                return ServiceResult<UserDto>.Ok(dto!);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating Auth0 user {UserId}", userId);
                return ServiceResult<UserDto>.Fail("Auth0.UpdateUserFailed", ex.Message);
            }
        }
    }
}

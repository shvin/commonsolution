using CS.Infra.AzureAD.Interfaces;
using CS.Base.Entities.Infrastructure.AzureAD;
using Microsoft.Graph.Models;
using Microsoft.Graph;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CS.Infra.AzureAD.Auth;
using CS.Infra.AzureAD.Config;
using Microsoft.Extensions.Options;
using Microsoft.Graph.Models.ODataErrors;

namespace CS.Infra.AzureAD.Services
{
    public class GraphUserService : IUserService
    {
        private readonly GraphServiceClient _graphClient;
        private readonly GraphApiOptions _options;
        private readonly string _issuer;

        public GraphUserService(IOptions<GraphApiOptions> options)
        {
            var _options = options.Value;
            var authProvider = new GraphAuthProvider(_options.TenantId, _options.ClientId, _options.ClientSecret);
            _graphClient = authProvider.GetAuthenticatedGraphClient();
            _issuer = _options.Issuer;
        }
        public async Task<GraphUserResult> CreateUserAsync(CreateUserRequest request)
        {
            try
            {
                var user = new User
                {
                    DisplayName = request.DisplayName,
                    Identities = new List<ObjectIdentity>
            {
                new ObjectIdentity
                {
                    SignInType = "emailAddress",
                    Issuer = _issuer,
                    IssuerAssignedId = request.Email
                }
            },
                    PasswordProfile = new PasswordProfile
                    {
                        Password = request.Password,
                        ForceChangePasswordNextSignIn = false
                    },
                    PasswordPolicies = "DisablePasswordExpiration",
                    AccountEnabled = true
                };

                var createdUser = await _graphClient.Users.PostAsync(user);

                return GraphUserResult.SuccessResult(createdUser);
            }
            catch (ODataError odataError) when (odataError.Error?.Code == "Request_BadRequest"
                   && odataError.Error.Message.Contains("already exists", StringComparison.OrdinalIgnoreCase))
            {
                return GraphUserResult.AlreadyExists("A user with this email already exists.");
            }
            catch (ServiceException ex) when (ex.Message.Contains("already exists", StringComparison.OrdinalIgnoreCase))
            {
                return GraphUserResult.AlreadyExists("A user with this email already exists.");
            }
            catch (ServiceException ex)
            {
                return GraphUserResult.Failure("500", ex.Message);
            }
            catch (Exception ex)
            {
                return GraphUserResult.Failure("UnhandledException", ex.Message);
            }
        }
    }
}

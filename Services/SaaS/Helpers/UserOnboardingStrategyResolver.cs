using CS.Base.Interfaces.SaaS;

namespace CS.Services.SaaS.Helpers
{
    public class UserOnboardingStrategyResolver : IUserOnboardingStrategyResolver
    {
        private readonly FreeUserOnboardingStrategy _free;
        /*private readonly TeamUserOnboardingStrategy _team;*/

        public UserOnboardingStrategyResolver(FreeUserOnboardingStrategy free/*, TeamUserOnboardingStrategy team*/)
        {
            _free = free;
            /*_team = team;*/
        }

        public IUserOnboardingStrategy Resolve(string? inviteToken)
            => string.IsNullOrWhiteSpace(inviteToken) ? _free : null/*_team*/;
    }
}

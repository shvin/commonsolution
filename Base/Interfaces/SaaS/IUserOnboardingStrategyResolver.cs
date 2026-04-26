namespace CS.Base.Interfaces.SaaS
{
    public interface IUserOnboardingStrategyResolver
    {
        IUserOnboardingStrategy Resolve(string? inviteToken);
    }
}

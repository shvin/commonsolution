using CS.Base.Domain.UserIdentity;
using CS.Base.Interfaces.UserIdentity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace CS.WebMVC.Shared.WebFoundation.Controllers
{
    /// <summary>
    /// Base controller for all authenticated application controllers.
    /// Resolves the caller's identity once per request via OnActionExecuting
    /// and exposes it as <see cref="CurrentIdentity"/> so individual actions
    /// never need to call IIdentityNormalizer directly.
    ///
    /// Anonymous controllers (AccountController, HomeControllers) may also
    /// inherit this base — CurrentIdentity will simply be null for
    /// unauthenticated requests.
    /// </summary>
    public abstract class AppControllerBase : Controller
    {
        private readonly IIdentityNormalizer _identityNormalizer;

        /// <summary>
        /// The normalised identity of the current caller.
        /// Populated before every action runs. Null when the request is anonymous.
        /// </summary>
        protected NormalizedIdentity CurrentIdentity { get; private set; }

        protected AppControllerBase(IIdentityNormalizer identityNormalizer)
        {
            _identityNormalizer = identityNormalizer;
        }

        public override void OnActionExecuting(ActionExecutingContext context)
        {
            if (User.Identity?.IsAuthenticated == true)
                CurrentIdentity = _identityNormalizer.Normalize(User);

            base.OnActionExecuting(context);
        }
    }
}

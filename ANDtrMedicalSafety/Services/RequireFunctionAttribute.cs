using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace ANDtrMedicalSafety.Services
{
    /// <summary>
    /// Replaces [Authorize(Roles = "...")]. Access is granted only if an administrator
    /// has switched the function on for the signed-in user's role (US4).
    /// Usage: [RequireFunction(AppFunctions.RiskReviews)]
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false)]
    public class RequireFunctionAttribute : TypeFilterAttribute
    {
        public RequireFunctionAttribute(string functionKey)
            : base(typeof(RequireFunctionFilter))
        {
            Arguments = new object[] { functionKey };
        }
    }

    public class RequireFunctionFilter : IAsyncAuthorizationFilter
    {
        private readonly IPermissionService _permissions;
        private readonly string _functionKey;

        public RequireFunctionFilter(IPermissionService permissions, string functionKey)
        {
            _permissions = permissions;
            _functionKey = functionKey;
        }

        public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
        {
            var user = context.HttpContext.User;

            if (user.Identity?.IsAuthenticated != true)
            {
                context.Result = new ChallengeResult();
                return;
            }

            if (!await _permissions.HasAccessAsync(user, _functionKey))
            {
                context.Result = new ForbidResult();
            }
        }
    }
}

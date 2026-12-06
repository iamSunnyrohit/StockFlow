using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.ActionConstraints;
using Microsoft.AspNetCore.Mvc.ApplicationModels;
using Microsoft.AspNetCore.Mvc.Authorization;
using StockFlow.Application.Common;

namespace StockFlow.Api.Authorization;

// Role rules for every controller action, in one place:
//   * GET / HEAD / OPTIONS  -> any authenticated user (the fallback policy)
//   * every other method    -> Manager or Admin
//   * actions named "Deactivate" or "Adjust" -> Admin only
// An action or controller that carries its own [Authorize] or
// [AllowAnonymous] is left alone.
public class RoleAuthorizationConvention : IApplicationModelConvention
{
    private static readonly HashSet<string> AdminOnlyActions =
        new(StringComparer.OrdinalIgnoreCase) { "Deactivate", "Adjust" };

    private static readonly string[] ReadMethods = { "GET", "HEAD", "OPTIONS" };

    private static readonly AuthorizationPolicy ManagerPolicy =
        new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .RequireRole(Roles.Admin, Roles.Manager)
            .Build();

    private static readonly AuthorizationPolicy AdminPolicy =
        new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .RequireRole(Roles.Admin)
            .Build();

    public void Apply(ApplicationModel application)
    {
        foreach (var controller in application.Controllers)
        {
            var controllerHasRules =
                controller.Attributes.OfType<IAuthorizeData>().Any()
                || controller.Attributes.OfType<IAllowAnonymous>().Any();

            foreach (var action in controller.Actions)
            {
                if (controllerHasRules
                    || action.Attributes.OfType<IAuthorizeData>().Any()
                    || action.Attributes.OfType<IAllowAnonymous>().Any())
                {
                    continue;
                }

                if (AdminOnlyActions.Contains(action.ActionName))
                {
                    action.Filters.Add(new AuthorizeFilter(AdminPolicy));
                }
                else if (!IsReadOnly(action))
                {
                    action.Filters.Add(new AuthorizeFilter(ManagerPolicy));
                }
            }
        }
    }

    private static bool IsReadOnly(ActionModel action)
    {
        var methods = action.Selectors
            .SelectMany(selector => selector.ActionConstraints)
            .OfType<HttpMethodActionConstraint>()
            .SelectMany(constraint => constraint.HttpMethods)
            .ToList();

        return methods.Count > 0 && methods.All(method =>
            ReadMethods.Contains(method, StringComparer.OrdinalIgnoreCase));
    }
}

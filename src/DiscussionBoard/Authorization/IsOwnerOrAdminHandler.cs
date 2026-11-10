using System.Security.Claims;
using DiscussionBoard.Models;
using Microsoft.AspNetCore.Authorization;

namespace DiscussionBoard.Authorization;

public class IsOwnerOrAdminHandler : AuthorizationHandler<IsOwnerOrAdminRequirement, DiscussionBase>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        IsOwnerOrAdminRequirement requirement,
        DiscussionBase resource)
    {
        if (context.User.IsInRole(ApplicationRoles.Admin))
        {
            context.Succeed(requirement);
            return Task.CompletedTask;
        }

        string? userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (userId is not null && userId == resource.ApplicationUserId)
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}

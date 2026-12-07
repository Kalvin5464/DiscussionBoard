using System.Security.Claims;
using DiscussionBoard.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;

namespace DiscussionBoard.Authorization;

public class ApplicationAuthorizationService : IApplicationAuthorizationService
{
    private readonly IAuthorizationService _authorizationService;
    private readonly UserManager<ApplicationUser> _userManager;

    public ApplicationAuthorizationService(
        IAuthorizationService authorizationService,
        UserManager<ApplicationUser> userManager)
    {
        _authorizationService = authorizationService;
        _userManager = userManager;
    }

    public async Task<bool> CanEditAsync(ClaimsPrincipal user, DiscussionBase resource)
    {
        AuthorizationResult result = await _authorizationService.AuthorizeAsync(
            user, resource, ApplicationAuthorizationPolicies.IsOwnerOrAdmin);

        return result.Succeeded;
    }

    public async Task<IdentityResult> AddRoleAsync(
        ClaimsPrincipal currentUser, string targetUserId, string role)
    {
        if (!currentUser.IsInRole(ApplicationRoles.Admin))
        {
            return IdentityResult.Failed(new IdentityError
            {
                Description = "Only administrators can assign roles."
            });
        }

        var actorId = currentUser.FindFirstValue(ClaimTypes.NameIdentifier);

        var actor = actorId is null
            ? null
            : await _userManager.FindByIdAsync(actorId);

        if (actor is null ||
            !await _userManager.IsInRoleAsync(actor, ApplicationRoles.Admin))
        {
            return IdentityResult.Failed(new IdentityError
            {
                Description = "Administrator membership could not be verified."
            });
        }

        if (role != ApplicationRoles.Admin)
        {
            return IdentityResult.Failed(new IdentityError
            {
                Description = "Invalid role."
            });
        }

        ApplicationUser? targetUser =
            await _userManager.FindByIdAsync(targetUserId);

        if (targetUser is null)
        {
            return IdentityResult.Failed(new IdentityError
            {
                Description = "The selected user could not be found."
            });
        }

        if (await _userManager.IsInRoleAsync(targetUser, role))
        {
            return IdentityResult.Failed(new IdentityError
            {
                Description = "That user already has this role."
            });
        }

        return await _userManager.AddToRoleAsync(targetUser, role);
    }

    public async Task<IdentityResult> RemoveRoleAsync(
        ClaimsPrincipal currentUser, string targetUserId, string role)
    {
        if (!currentUser.IsInRole(ApplicationRoles.Admin))
        {
            return IdentityResult.Failed(new IdentityError
            {
                Description = "Only administrators can remove roles."
            });
        }

        var actorId = currentUser.FindFirstValue(ClaimTypes.NameIdentifier);

        var actor = actorId is null
            ? null
            : await _userManager.FindByIdAsync(actorId);

        if (actor is null ||
            !await _userManager.IsInRoleAsync(actor, ApplicationRoles.Admin))
        {
            return IdentityResult.Failed(new IdentityError
            {
                Description = "Administrator membership could not be verified."
            });
        }

        if (role != ApplicationRoles.Admin)
        {
            return IdentityResult.Failed(new IdentityError
            {
                Description = "Invalid role."
            });
        }

        if (role == ApplicationRoles.Admin && targetUserId == actorId)
        {
            return IdentityResult.Failed(new IdentityError
            {
                Description = "You cannot remove your own Administrator role."
            });
        }

        ApplicationUser? targetUser =
            await _userManager.FindByIdAsync(targetUserId);

        if (targetUser is null)
        {
            return IdentityResult.Failed(new IdentityError
            {
                Description = "The selected user could not be found."
            });
        }

        if (role == ApplicationRoles.Admin)
        {
            IList<ApplicationUser> admins =
                await _userManager.GetUsersInRoleAsync(ApplicationRoles.Admin);

            if (admins.Count <= 1)
            {
                return IdentityResult.Failed(new IdentityError
                {
                    Description = "At least one administrator must remain."
                });
            }
        }

        return await _userManager.RemoveFromRoleAsync(targetUser, role);
    }
}

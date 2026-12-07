using DiscussionBoard.Authorization;
using DiscussionBoard.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace DiscussionBoard.Pages.Admin;

[Authorize(Roles = ApplicationRoles.Admin)]
public class UsersModel : PageModel
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IApplicationAuthorizationService _authorizationService;

    public UsersModel(
        UserManager<ApplicationUser> userManager,
        IApplicationAuthorizationService authorizationService)
    {
        _userManager = userManager;
        _authorizationService = authorizationService;
    }

    [BindProperty]
    public string? SelectedUserId { get; set; }

    public List<SelectListItem> UserOptions { get; set; } = new();

    public ApplicationUser? SelectedUser { get; set; }

    public bool SelectedUserIsAdmin { get; set; }

    [TempData]
    public string? StatusMessage { get; set; }

    [TempData]
    public bool StatusIsError { get; set; }

    public async Task OnGetAsync(string? selectedUserId)
    {
        LoadUserOptions();

        if (!string.IsNullOrEmpty(selectedUserId))
        {
            SelectedUserId = selectedUserId;

            await LoadSelectedUserAsync(
                selectedUserId);
        }
    }

    public async Task<IActionResult> OnPostSelectUserAsync()
    {
        LoadUserOptions();

        if (!string.IsNullOrEmpty(SelectedUserId))
        {
            await LoadSelectedUserAsync(
                SelectedUserId);
        }

        return Page();
    }

    public Task<IActionResult> OnPostAddAsync()
    {
        return OnPostUpdateRoleAsync("add");
    }

    public Task<IActionResult> OnPostRemoveAsync()
    {
        return OnPostUpdateRoleAsync("remove");
    }

    public async Task<IActionResult> OnPostUpdateRoleAsync(
        string action)
    {
        if (string.IsNullOrEmpty(SelectedUserId))
        {
            StatusMessage = "No user was selected.";
            StatusIsError = true;

            return RedirectToPage();
        }

        if (action != "add" && action != "remove")
        {
            StatusMessage = "Invalid role operation.";
            StatusIsError = true;

            return RedirectToPage(new
            {
                selectedUserId = SelectedUserId
            });
        }

        IdentityResult result = action == "add"
            ? await _authorizationService.AddRoleAsync(
                User,
                SelectedUserId,
                ApplicationRoles.Admin)

            : await _authorizationService.RemoveRoleAsync(
                User,
                SelectedUserId,
                ApplicationRoles.Admin);

        StatusIsError = !result.Succeeded;

        StatusMessage = result.Succeeded
            ? action == "add"
                ? "The user was added to the Administrator role."
                : "The user was removed from the Administrator role."

            : string.Join(
                " ",
                result.Errors.Select(e => e.Description));

        return RedirectToPage(new
        {
            selectedUserId = SelectedUserId
        });
    }

    private void LoadUserOptions()
    {
        UserOptions = _userManager.Users
            .Select(u => new SelectListItem
            {
                Value = u.Id,
                Text = u.DisplayName + " (" + u.Email + ")"
            })
            .ToList();
    }

    private async Task LoadSelectedUserAsync(string userId)
    {
        SelectedUser =
            await _userManager.FindByIdAsync(userId);

        if (SelectedUser is not null)
        {
            SelectedUserIsAdmin =
                await _userManager.IsInRoleAsync(
                    SelectedUser,
                    ApplicationRoles.Admin);
        }
    }
}

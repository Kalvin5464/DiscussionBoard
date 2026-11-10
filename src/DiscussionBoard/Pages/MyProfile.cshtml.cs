using DiscussionBoard.Models;
using DiscussionBoard.Services;
using DiscussionBoard.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DiscussionBoard.Pages;

[Authorize]
public class MyProfileModel : PageModel
{
    public record AvatarOption(string Id, string DisplayName);

    public static readonly IReadOnlyList<AvatarOption> AvatarOptions =
    [
        new("default", "Default"),
        new("astronaut", "Astronaut"),
        new("robot", "Robot"),
        new("fox", "Fox"),
        new("owl", "Owl")
    ];

    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IUserProfileService _profileService;

    public MyProfileModel(
        UserManager<ApplicationUser> userManager,
        IUserProfileService profileService)
    {
        _userManager = userManager;
        _profileService = profileService;
    }

    [BindProperty]
    public UserProfile Input { get; set; } = new();

    [TempData]
    public string? StatusMessage { get; set; }

    public static bool IsValidAvatar(string? id)
    {
        return AvatarOptions.Any(x => x.Id == id);
    }

    public async Task<IActionResult> OnGetAsync()
    {
        ApplicationUser? user = await _userManager.GetUserAsync(User);

        if (user is null)
            return Challenge();

        Input.DisplayName = user.DisplayName;
        Input.AvatarId = user.AvatarId;

        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        ApplicationUser? user = await _userManager.GetUserAsync(User);

        if (user is null)
            return Challenge();

        Input.DisplayName = Input.DisplayName.Trim();

        if (!ModelState.IsValid)
            return Page();

        if (!IsValidAvatar(Input.AvatarId))
        {
            ModelState.AddModelError(
                "Input.AvatarId",
                "Invalid avatar.");

            return Page();
        }

        bool available =
            await _profileService.IsDisplayNameAvailableAsync(
                Input.DisplayName,
                user.Id);

        if (!available)
        {
            ModelState.AddModelError(
                "Input.DisplayName",
                "Display name already exists.");

            return Page();
        }

        user.DisplayName = Input.DisplayName;
        user.AvatarId = Input.AvatarId;

        IdentityResult result =
            await _userManager.UpdateAsync(user);

        if (!result.Succeeded)
        {
            foreach (IdentityError error in result.Errors)
            {
                ModelState.AddModelError(
                    string.Empty,
                    error.Description);
            }

            return Page();
        }

        StatusMessage = "Profile updated successfully.";

        return RedirectToPage();
    }
}

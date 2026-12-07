using System.ComponentModel.DataAnnotations;
using DiscussionBoard.Models;
using DiscussionBoard.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DiscussionBoard.Areas.Identity.Pages.Account;

[AllowAnonymous]
public class RegisterModel : PageModel
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly IUserProfileService _profileService;

    public RegisterModel(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        IUserProfileService profileService)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _profileService = profileService;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public string? ReturnUrl { get; set; }

    public class InputModel
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        [StringLength(60, MinimumLength = 2)]
        public string DisplayName { get; set; } = string.Empty;

        [Required]
        public string AvatarId { get; set; } = AvatarCatalog.DefaultId;

        [Required]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Password)]
        [Compare(nameof(Password))]
        public string ConfirmPassword { get; set; } = string.Empty;
    }

    public void OnGet(string? returnUrl = null)
    {
        ReturnUrl = returnUrl;
    }

    public async Task<IActionResult> OnPostAsync(
        string? returnUrl = null)
    {
        ReturnUrl = returnUrl;

        Input.DisplayName =
            Input.DisplayName?.Trim() ?? string.Empty;

        if (Input.DisplayName.Length < 2 ||
            Input.DisplayName.Length > 60)
        {
            ModelState.AddModelError(
                "Input.DisplayName",
                "Display name must contain 2 to 60 characters.");
        }

        if (!AvatarCatalog.IsValid(Input.AvatarId))
        {
            ModelState.AddModelError(
                "Input.AvatarId",
                "Invalid avatar selected.");
        }

        if (!ModelState.IsValid)
        {
            return Page();
        }

        bool available =
            await _profileService.IsDisplayNameAvailableAsync(
                Input.DisplayName);

        if (!available)
        {
            ModelState.AddModelError(
                "Input.DisplayName",
                "Display name already exists.");

            return Page();
        }

        var user = new ApplicationUser
        {
            UserName = Input.Email,
            Email = Input.Email,
            DisplayName = Input.DisplayName,
            AvatarId = Input.AvatarId
        };

        IdentityResult result =
            await _userManager.CreateAsync(
                user,
                Input.Password);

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

        if (!_userManager.Options.SignIn.RequireConfirmedAccount)
        {
            await _signInManager.SignInAsync(
                user,
                isPersistent: false);
        }
        else
        {
            return RedirectToPage("/Account/Login",
                new { area = "Identity", returnUrl });
        }

        return LocalRedirect(
            Url.IsLocalUrl(returnUrl)
                ? returnUrl!
                : Url.Content("~/"));
    }
}

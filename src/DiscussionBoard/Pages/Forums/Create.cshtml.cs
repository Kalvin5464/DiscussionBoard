using DiscussionBoard.Authorization;
using DiscussionBoard.Models;
using DiscussionBoard.Services;
using DiscussionBoard.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DiscussionBoard.Pages.Forums;

[Authorize(Roles = ApplicationRoles.Admin)]
public class CreateModel : PageModel
{
    private readonly ForumService _forumService;

    public CreateModel(ForumService forumService)
    {
        _forumService = forumService;
    }

    [BindProperty]
    public ForumInput Input { get; set; } = new();

    public IActionResult OnGet()
    {
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        if (string.IsNullOrWhiteSpace(Input.Name))
        {
            ModelState.AddModelError(
                "Input.Name",
                "A forum name is required.");

            return Page();
        }

        var forum = new Forum
        {
            Name = Input.Name.Trim(),
            Description = Input.Description?.Trim()
                          ?? string.Empty
        };

        await _forumService.AddAsync(forum);

        return RedirectToPage(
            "/Forums/Details",
            new { id = forum.Id });
    }
}

using System.Security.Claims;
using DiscussionBoard.Authorization;
using DiscussionBoard.Models;
using DiscussionBoard.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DiscussionBoard.Pages.Discussions;

[Authorize]
public class ThreadEditModel : PageModel
{
    private readonly DiscussionThreadService _threadService;
    private readonly IApplicationAuthorizationService _authorizationService;
    private readonly ILogger<ThreadEditModel> _logger;

    public ThreadEditModel(
        DiscussionThreadService threadService,
        IApplicationAuthorizationService authorizationService,
        ILogger<ThreadEditModel> logger)
    {
        _threadService = threadService;
        _authorizationService = authorizationService;
        _logger = logger;
    }

    [BindProperty] public DiscussionEditViewModel Input { get; set; } = new();

    public int ThreadId { get; set; }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        DiscussionThread? thread = await _threadService.GetAsync(id);
        if (thread is null)
        {
            return NotFound();
        }

        if (!await _authorizationService.CanEditAsync(User, thread))
        {
            return Forbid();
        }

        ThreadId = thread.Id;
        Input.Title = thread.Title;
        Input.Content = thread.Content;
        return Page();
    }


        public async Task<IActionResult> OnPostAsync(int id)
        {
            ThreadId = id;

            DiscussionThread? thread = await _threadService.GetAsync(id);
            if (thread is null)
            {
                return NotFound();
            }

            if (!await _authorizationService.CanEditAsync(User, thread))
            {
                _logger.LogWarning(
                    "User {UserId} was denied permission to edit thread {ThreadId}",
                    User.FindFirstValue(ClaimTypes.NameIdentifier),
                    thread.Id);
                return Forbid();
            }



            if (!ModelState.IsValid)
            {
                return Page();
            }

            thread.Title = Input.Title;
            thread.Content = Input.Content;

            await _threadService.UpdateAsync(thread);

            return RedirectToPage("/Discussions/Details", new { threadId = thread.Id });
        }
    }


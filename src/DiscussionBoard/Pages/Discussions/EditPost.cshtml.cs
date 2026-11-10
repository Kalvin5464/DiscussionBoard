using DiscussionBoard.Authorization;
using DiscussionBoard.Models;
using DiscussionBoard.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DiscussionBoard.Pages.Discussions;

[Authorize]
public class EditPostModel : PageModel
{
    private readonly PostService _postService;
    private readonly IApplicationAuthorizationService _authorizationService;

    public EditPostModel(PostService postService, IApplicationAuthorizationService authorizationService)
    {
        _postService = postService;
        _authorizationService = authorizationService;
    }

    [BindProperty]
    public DiscussionEditViewModel Input { get; set; } = new();

    public int ThreadId { get; set; }
    public int PostId { get; set; }

    public async Task<IActionResult> OnGetAsync(int threadId, int postId)
    {
        ThreadId = threadId;
        PostId = postId;

        Post? post = await _postService.GetAsync(postId);
        if (post is null || post.DiscussionThreadId != threadId)
        {
            return NotFound();
        }

        if (!await _authorizationService.CanEditAsync(User, post))
        {
            return Forbid();
        }

        Input.Title = post.Title;
        Input.Content = post.Content;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int threadId, int postId)
    {
        ThreadId = threadId;
        PostId = postId;

        Post? post = await _postService.GetAsync(postId);
        if (post is null || post.DiscussionThreadId != threadId)
        {
            return NotFound();
        }

        if (!await _authorizationService.CanEditAsync(User, post))
        {
            return Forbid();
        }

        if (!ModelState.IsValid)
        {
            return Page();
        }

        post.Title = Input.Title;
        post.Content = Input.Content;

        await _postService.UpdateAsync(post);

        return RedirectToPage("/Discussions/Details", new { threadId });
    }
}

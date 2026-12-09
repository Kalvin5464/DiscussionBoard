using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using DiscussionBoard.Authorization;
using DiscussionBoard.Models;
using DiscussionBoard.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DiscussionBoard.Pages.Discussions;

/// <summary>Manages discussions and replies.</summary>
public class DetailsModel : PageModel
{
    private readonly DiscussionThreadService _threadService;
    private readonly PostService _postService;
    private readonly IApplicationAuthorizationService _authorizationService;

    /// <summary>Initializes the discussion page.</summary>
    public DetailsModel(
        DiscussionThreadService threadService,
        PostService postService,
        IApplicationAuthorizationService authorizationService)
    {
        _threadService = threadService;
        _postService = postService;
        _authorizationService = authorizationService;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public DiscussionThread? Thread { get; set; }
    public List<PostTreeBuilder.Node> PostTree { get; set; } = new();
    public bool CanEditThread { get; set; }

    /// <summary>Loads the discussion and visible posts.</summary>
    public async Task<IActionResult> OnGetAsync(int threadId)
    {
        Thread = await _threadService.GetAsync(threadId);

        if (Thread is null)
        {
            return NotFound();
        }

        CanEditThread = await _authorizationService
            .CanEditAsync(User, Thread);

        var posts = await _postService.GetForThreadAsync(threadId);

        PostTree = PostTreeBuilder.Build(posts);

        return Page();
    }

    /// <summary>Creates a reply to a discussion.</summary>
    public async Task<IActionResult> OnPostReplyAsync(int threadId)
    {
        if (User.Identity?.IsAuthenticated != true)
        {
            return Challenge();
        }

        if (!ModelState.IsValid)
        {
            return await OnGetAsync(threadId);
        }

        string? userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (userId is null)
        {
            return Challenge();
        }

        Thread = await _threadService.GetAsync(threadId);

        if (Thread is null)
        {
            return NotFound();
        }

        if (Input.ParentPostId.HasValue)
        {
            var parent = await _postService.GetAsync(
                Input.ParentPostId.Value);

            if (parent is null ||
                parent.DiscussionThreadId != threadId)
            {
                return BadRequest("Parent post is unavailable.");
            }
        }

        var post = new DiscussionBoard.Models.Post
        {
            DiscussionThreadId = threadId,
            ParentPostId = Input.ParentPostId,
            Title = string.Empty,
            Content = Input.Content,
            ApplicationUserId = userId,
            CreatedAt = DateTimeOffset.UtcNow
        };

        try
        {
            await _postService.AddAsync(post);
        }
        catch (InvalidOperationException)
        {
            return BadRequest("The discussion or parent post is unavailable.");
        }

        return RedirectToPage(new { threadId });
    }

    /// <summary>Stores reply input.</summary>
    public class InputModel
    {
        public int? ParentPostId { get; set; }

        [Required]
        [MaxLength(10000)]
        public string Content { get; set; } = string.Empty;
    }
}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DiscussionBoard.Pages.Posts;

[Authorize]
public class EditPostModel : PageModel
{
    public void OnGet()
    {
    }
}

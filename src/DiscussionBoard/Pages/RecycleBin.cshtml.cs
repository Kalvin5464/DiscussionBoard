using DiscussionBoard.Models;
using DiscussionBoard.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DiscussionBoard.Pages;

/// <summary>Manages the recycle bin.</summary>
[Authorize]
public class RecycleBinModel(
    RecycleBinService recycleBinService) : PageModel
{
    /// <summary>Stores deleted items.</summary>
    public List<DiscussionBase> DeletedItems { get; private set; } = new();

    /// <summary>Loads authorized deleted items.</summary>
    public async Task OnGetAsync()
    {
        DeletedItems =
            await recycleBinService.GetDeletedAsync(User);
    }

    /// <summary>Restores deleted content.</summary>
    public async Task<IActionResult> OnPostRestoreAsync(
        int id, bool isPost)
    {
        if (!ModelState.IsValid)
            return BadRequest();

        bool restored = await recycleBinService
            .SetDeletedAsync(User, id, isPost, false);

        if (!restored)
            return Forbid();

        return RedirectToPage();
    }

    /// <summary>Soft-deletes content.</summary>
    public async Task<IActionResult> OnPostDeleteAsync(
        int id, bool isPost)
    {
        if (!ModelState.IsValid)
            return BadRequest();

        bool deleted = await recycleBinService
            .SetDeletedAsync(User, id, isPost, true);

        if (!deleted)
            return Forbid();

        return RedirectToPage();
    }
}

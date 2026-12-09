using System.Security.Claims;
using DiscussionBoard.Authorization;
using DiscussionBoard.Data;
using DiscussionBoard.Models;
using Microsoft.EntityFrameworkCore;

namespace DiscussionBoard.Services;

public class RecycleBinService(
    ApplicationDbContext context,
    IApplicationAuthorizationService authorization,
    ILogger<RecycleBinService> logger)
{

    public async Task<bool> SetDeletedAsync(
        ClaimsPrincipal user,
        int id,
        bool isPost,
        bool deleted)
    {
        string? userId =
            user.FindFirstValue(ClaimTypes.NameIdentifier);

        if (user.Identity?.IsAuthenticated != true ||
            string.IsNullOrEmpty(userId))
        {
            return false;
        }

        DiscussionBase? item;

        if (isPost)
        {
            item = await context.Posts.FindAsync(id);
        }
        else
        {
            item = await context.DiscussionThreads.FindAsync(id);
        }

        if (item is null ||
            !await authorization.CanEditAsync(user, item))
        {
            return false;
        }

        if (item.IsDeleted == deleted)
        {
            return true;
        }

        item.IsDeleted = deleted;

        item.DeletedAt = deleted
            ? DateTimeOffset.UtcNow
            : null;

        item.DeletedByUserId = deleted
            ? userId
            : null;

        await context.SaveChangesAsync();

        logger.LogInformation(
            "Content {ContentId}, IsPost {IsPost}, " +
            "IsDeleted {IsDeleted}, changed by {UserId}",
            id, isPost, deleted, userId);

        return true;
    }

    public async Task<List<DiscussionBase>> GetDeletedAsync(
        ClaimsPrincipal user)
    {
        string? userId =
            user.FindFirstValue(ClaimTypes.NameIdentifier);

        if (user.Identity?.IsAuthenticated != true ||
            string.IsNullOrEmpty(userId))
        {
            return new List<DiscussionBase>();
        }

        bool isAdmin = user.IsInRole(ApplicationRoles.Admin);

        var threads = await context.DiscussionThreads
            .AsNoTracking()
            .Where(t => t.IsDeleted &&
                (isAdmin || t.ApplicationUserId == userId))
            .ToListAsync();

        var posts = await context.Posts
            .AsNoTracking()
            .Where(p => p.IsDeleted &&
                (isAdmin || p.ApplicationUserId == userId))
            .ToListAsync();

        var items = new List<DiscussionBase>();

        items.AddRange(threads);
        items.AddRange(posts);

        return items
            .OrderByDescending(item => item.DeletedAt)
            .ToList();
    }
}

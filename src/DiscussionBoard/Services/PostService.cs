using DiscussionBoard.Data;
using DiscussionBoard.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace DiscussionBoard.Services;

public class PostService
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<PostService> _logger;

    public PostService(ApplicationDbContext context)
        : this(context, NullLogger<PostService>.Instance)
    {
    }

    public PostService(
        ApplicationDbContext context,
        ILogger<PostService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<List<Post>> GetForThreadAsync(int threadId)
    {
        return await _context.Posts
            .Include(p => p.ApplicationUser)
            .Where(p => p.DiscussionThreadId == threadId &&
                        !p.IsDeleted)
            .ToListAsync();
    }

    public async Task AddAsync(Post post)
    {
        _context.Posts.Add(post);

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(
                ex,
                "Failed to save new post for thread {ThreadId}",
                post.DiscussionThreadId);

            throw;
        }
    }

    public async Task<Post?> GetAsync(int id)
    {
        return await _context.Posts
            .FirstOrDefaultAsync(
                p => p.Id == id && !p.IsDeleted);
    }

    public async Task UpdateAsync(Post post)
    {
        try
        {
            string title = post.Title;
            string content = post.Content;

            Post? stored =
                await _context.Posts.FindAsync(post.Id);

            if (stored is null || stored.IsDeleted)
            {
                throw new InvalidOperationException(
                    "The requested post was not found.");
            }

            stored.Title = title;
            stored.Content = content;

            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(
                ex,
                "Failed to update post {PostId}",
                post.Id);

            throw;
        }
    }
}

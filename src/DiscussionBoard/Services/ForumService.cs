using DiscussionBoard.Data;
using DiscussionBoard.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace DiscussionBoard.Services;

public class ForumService
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<ForumService> _logger;

    public ForumService(ApplicationDbContext context)
        : this(context, NullLogger<ForumService>.Instance)
    {
    }

    public ForumService(
        ApplicationDbContext context,
        ILogger<ForumService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<List<Forum>> GetAllAsync()
    {
        return await _context.Forums
            .Where(f => !f.IsDeleted)
            .ToListAsync();
    }

    public async Task<Forum?> GetAsync(int id)
    {
        return await _context.Forums
            .FirstOrDefaultAsync(
                f => f.Id == id && !f.IsDeleted);
    }

    public async Task AddAsync(Forum forum)
    {
        _context.Forums.Add(forum);

        try
        {
            await _context.SaveChangesAsync();

            _logger.LogInformation(
                "Forum {ForumId} created with name {ForumName}",
                forum.Id,
                forum.Name);
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(
                ex,
                "Failed to save new forum {ForumName}",
                forum.Name);

            throw;
        }
    }
}

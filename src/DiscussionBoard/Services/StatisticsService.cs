using DiscussionBoard.Data;
using Microsoft.EntityFrameworkCore;

namespace DiscussionBoard.Services;

/// <summary>Retrieves community statistics.</summary>
public class StatisticsService(ApplicationDbContext context)
{
    /// <summary>Counts registered users and visible content.</summary>
    public async Task<(int Users, int Forums, int Discussions, int Posts)> GetAsync()
    {
        int users = await context.Users.CountAsync();

        int forums = await context.Forums
            .CountAsync(f => !f.IsDeleted);

        int discussions = await context.DiscussionThreads
            .CountAsync(t => !t.IsDeleted && !t.Forum.IsDeleted);

        var postCounts = await context.Database.SqlQueryRaw<int>(
            """
            WITH RECURSIVE VisiblePosts(Id, DiscussionThreadId) AS
            (
                SELECT p.Id, p.DiscussionThreadId
                FROM Posts p
                JOIN DiscussionThreads t
                    ON t.Id = p.DiscussionThreadId
                JOIN Forums f ON f.Id = t.ForumId
                WHERE p.IsDeleted = 0
                    AND t.IsDeleted = 0
                    AND f.IsDeleted = 0
                    AND p.ParentPostId IS NULL

                UNION

                SELECT p.Id, p.DiscussionThreadId
                FROM Posts p
                JOIN VisiblePosts v
                    ON p.ParentPostId = v.Id
                    AND p.DiscussionThreadId = v.DiscussionThreadId
                WHERE p.IsDeleted = 0
            )
            SELECT COUNT(*) AS Value FROM VisiblePosts
            """).ToListAsync();

        return (users, forums, discussions, postCounts.Single());
    }
}

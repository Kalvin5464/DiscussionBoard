using DiscussionBoard.Data;
using Microsoft.EntityFrameworkCore;

namespace DiscussionBoard.Services;

public class UserProfileService : IUserProfileService
{
    private readonly ApplicationDbContext _db;

    public UserProfileService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<bool> IsDisplayNameAvailableAsync(
        string displayName,
        string? excludeUserId = null)
    {
        displayName = displayName.Trim();

        if (displayName.Length < 2 ||
            displayName.Length > 60)
        {
            return false;
        }

        return !await _db.Users.AnyAsync(user =>
            user.Id != excludeUserId &&
            user.DisplayName.ToUpper() ==
            displayName.ToUpper());
    }
}

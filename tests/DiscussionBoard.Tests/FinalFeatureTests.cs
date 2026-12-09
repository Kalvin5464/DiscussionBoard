using System.Security.Claims;
using DiscussionBoard.Authorization;
using DiscussionBoard.Data;
using DiscussionBoard.Models;
using DiscussionBoard.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace DiscussionBoard.Tests;

/// <summary>Tests the Recycle Bin and Statistics features.</summary>
public class FinalFeatureTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly ServiceProvider _provider;
    private readonly IServiceScope _scope;
    private readonly ApplicationDbContext _context;
    private readonly RecycleBinService _recycleBin;
    private readonly StatisticsService _statistics;

    private readonly DiscussionThread _discussion;

    /// <summary>Sets up the test database and services.</summary>
    public FinalFeatureTests()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();

        var services = new ServiceCollection();

        services.AddLogging();

        services.AddDbContext<ApplicationDbContext>(
            options => options.UseSqlite(_connection));

        services.AddIdentityCore<ApplicationUser>()
            .AddEntityFrameworkStores<ApplicationDbContext>();

        services.AddAuthorization(options =>
        {
            options.AddPolicy(
                ApplicationAuthorizationPolicies.IsOwnerOrAdmin,
                policy => policy.Requirements.Add(
                    new IsOwnerOrAdminRequirement()));
        });

        services.AddScoped<IAuthorizationHandler,
            IsOwnerOrAdminHandler>();

        services.AddScoped<IApplicationAuthorizationService,
            ApplicationAuthorizationService>();

        services.AddScoped<RecycleBinService>();
        services.AddScoped<StatisticsService>();

        _provider = services.BuildServiceProvider();
        _scope = _provider.CreateScope();

        _context = _scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        _recycleBin = _scope.ServiceProvider
            .GetRequiredService<RecycleBinService>();

        _statistics = _scope.ServiceProvider
            .GetRequiredService<StatisticsService>();

        _context.Database.EnsureCreated();

        var user = new ApplicationUser
        {
            Id = "user1",
            UserName = "user1"
        };

        var otherUser = new ApplicationUser
        {
            Id = "user2",
            UserName = "user2"
        };

        var forum = new Forum
        {
            Name = "Test Forum"
        };

        _context.AddRange(user, otherUser, forum);
        _context.SaveChanges();

        _discussion = new DiscussionThread
        {
            Title = "Test Discussion",
            Content = "Test Content",
            ForumId = forum.Id,
            ApplicationUserId = user.Id
        };

        _context.Add(_discussion);
        _context.SaveChanges();

        var post = new Post
        {
            Title = string.Empty,
            Content = "Test Reply",
            DiscussionThreadId = _discussion.Id,
            ApplicationUserId = user.Id
        };

        _context.Add(post);
        _context.SaveChanges();
    }

    private static ClaimsPrincipal CreateUser(string id)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, id)
        };

        return new ClaimsPrincipal(
            new ClaimsIdentity(claims, "Test"));
    }

    /// <summary>Tests deleting and restoring a discussion.</summary>
    [Fact]
    public async Task DeleteAndRestore()
    {
        var user = CreateUser("user1");

        bool deleted = await _recycleBin.SetDeletedAsync(
            user, _discussion.Id, false, true);

        Assert.True(deleted);
        Assert.True(_discussion.IsDeleted);
        Assert.NotNull(_discussion.DeletedAt);
        Assert.Equal("user1", _discussion.DeletedByUserId);
bool restored = await _recycleBin.SetDeletedAsync(
    user, _discussion.Id, false, false);

Assert.True(restored);
Assert.False(_discussion.IsDeleted);
Assert.Null(_discussion.DeletedAt);
}

/// <summary>Tests deletion and restoration by another user.</summary>
[Fact]
public async Task UnauthorizedUser()
{
    var user = CreateUser("user1");
    var otherUser = CreateUser("user2");

    bool deleted = await _recycleBin.SetDeletedAsync(
        otherUser, _discussion.Id, false, true);

    Assert.False(deleted);
    Assert.False(_discussion.IsDeleted);

    Assert.True(await _recycleBin.SetDeletedAsync(
        user, _discussion.Id, false, true));

    bool restored = await _recycleBin.SetDeletedAsync(
        otherUser, _discussion.Id, false, false);

    Assert.False(restored);
    Assert.True(_discussion.IsDeleted);
}

/// <summary>Tests statistics before and after deletion.</summary>
[Fact]
public async Task CheckStatistics()
{
    var user = CreateUser("user1");

    var counts = await _statistics.GetAsync();

    Assert.Equal(2, counts.Users);
    Assert.Equal(1, counts.Forums);
    Assert.Equal(1, counts.Discussions);
    Assert.Equal(1, counts.Posts);

    Assert.True(await _recycleBin.SetDeletedAsync(
        user, _discussion.Id, false, true));

    counts = await _statistics.GetAsync();

    Assert.Equal(0, counts.Discussions);
    Assert.Equal(0, counts.Posts);

    Assert.True(await _recycleBin.SetDeletedAsync(
        user, _discussion.Id, false, false));

    counts = await _statistics.GetAsync();

    Assert.Equal(1, counts.Discussions);
    Assert.Equal(1, counts.Posts);
}

/// <summary>Closes the test database.</summary>
public void Dispose()
{
    _scope.Dispose();
    _provider.Dispose();
    _connection.Dispose();
}
}

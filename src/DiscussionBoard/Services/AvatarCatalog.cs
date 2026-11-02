namespace DiscussionBoard.Services;

public static class AvatarCatalog
{
    public record AvatarOption(
        string Id,
        string Name,
        string ImagePath);

    public static readonly IReadOnlyList<AvatarOption> Options =
    [
        new("default", "Default", "/images/avatars/default.svg"),

    ];

    public static bool IsValid(string? avatarId)
    {
        return Options.Any(x =>
            x.Id.Equals(
                avatarId,
                StringComparison.OrdinalIgnoreCase));
    }

    public static string ImagePath(string? avatarId)
    {
        AvatarOption? option = Options.FirstOrDefault(x =>
            x.Id.Equals(
                avatarId,
                StringComparison.OrdinalIgnoreCase));

        return option?.ImagePath ??
               "/images/avatars/default.svg";
    }
}

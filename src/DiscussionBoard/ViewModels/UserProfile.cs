using System.ComponentModel.DataAnnotations;

namespace DiscussionBoard.ViewModels;

public class UserProfile
{
    [Required]
    [StringLength(60, MinimumLength = 2)]
    public string DisplayName { get; set; } = "";

    public string AvatarId { get; set; } = "default";
}

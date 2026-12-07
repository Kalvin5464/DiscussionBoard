using System.ComponentModel.DataAnnotations;

namespace DiscussionBoard.ViewModels;

public class ForumInput
{
    [Required(ErrorMessage = "A forum name is required.")]
    [MaxLength(100)]
    [Display(Name = "Forum Name")]
    public string Name { get; set; } = string.Empty;

    [MaxLength(500)]
    [Display(Name = "Description")]
    public string? Description { get; set; }
}

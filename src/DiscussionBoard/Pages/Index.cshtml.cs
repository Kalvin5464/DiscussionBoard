using DiscussionBoard.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DiscussionBoard.Pages;

/// <summary>Displays community statistics.</summary>
public class IndexModel(StatisticsService statisticsService) : PageModel
{
    public int Users { get; set; }
    public int Forums { get; set; }
    public int Discussions { get; set; }
    public int Posts { get; set; }

    public async Task OnGetAsync()
    {
        (Users, Forums, Discussions, Posts) =
            await statisticsService.GetAsync();
    }
}

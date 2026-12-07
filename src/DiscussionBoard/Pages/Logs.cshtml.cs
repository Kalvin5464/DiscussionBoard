using DiscussionBoard.Authorization;
using DiscussionBoard.Models;
using DiscussionBoard.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DiscussionBoard.Pages;

[Authorize(Roles = ApplicationRoles.Admin)]
public class Logs : PageModel
{
    private readonly ILogger<Logs> _logger;
    private readonly ILogReader _logReader;

    [BindProperty(SupportsGet = true)]
    public string Level { get; set; }

    public List<LogEntry> Entries { get; set; }

    public Logs(
        ILogger<Logs> logger,
        ILogReader logReader)
    {
        _logger = logger;
        _logReader = logReader;

        Level = string.Empty;
        Entries = new List<LogEntry>();
    }

    public IActionResult OnGet()
    {
        try
        {
            LoadLogs();
            FilterLogs();

            return Page();
        }
        catch
        {
            return RedirectToPage("/Error");
        }
    }

    private void LoadLogs()
    {
        try
        {
            Entries = _logReader.Read().ToList();
        }
        catch (Exception e)
        {
            _logger.LogError(
                e,
                "Unable to load logs");

            throw;
        }
    }

    private void FilterLogs()
    {
        if (string.IsNullOrEmpty(Level))
        {
            return;
        }

        for (int i = Entries.Count - 1; i >= 0; i--)
        {
            if (!string.Equals(
                    Entries[i].Level,
                    Level,
                    StringComparison.OrdinalIgnoreCase))
            {
                Entries.RemoveAt(i);
            }
        }
    }
}

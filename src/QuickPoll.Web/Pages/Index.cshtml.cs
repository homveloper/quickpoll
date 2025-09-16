using Microsoft.AspNetCore.Mvc.RazorPages;
using QuickPoll.Core.Entities;
using QuickPoll.Core.Interfaces;

namespace QuickPoll.Web.Pages;

public class IndexModel : PageModel
{
    private readonly IPollService _pollService;

    public IndexModel(IPollService pollService)
    {
        _pollService = pollService;
    }

    public IEnumerable<Poll> RecentPolls { get; private set; } = Enumerable.Empty<Poll>();
    public IEnumerable<Poll> TrendingPolls { get; private set; } = Enumerable.Empty<Poll>();

    // Simple stats properties
    public int TotalPolls => (RecentPolls.Count() + TrendingPolls.Count()) / 2; // Approximate since they might overlap
    public int TotalVotes => RecentPolls.Sum(p => p.TotalVotes);
    public int ActivePolls => RecentPolls.Count(p => p.IsActive);

    public async Task OnGetAsync()
    {
        try
        {
            // Load polls concurrently
            var recentTask = _pollService.GetRecentPollsAsync(12);
            var trendingTask = _pollService.GetTrendingPollsAsync(12);

            await Task.WhenAll(recentTask, trendingTask);

            RecentPolls = recentTask.Result;
            TrendingPolls = trendingTask.Result;
        }
        catch (Exception)
        {
            // Log error in production
            RecentPolls = Enumerable.Empty<Poll>();
            TrendingPolls = Enumerable.Empty<Poll>();
        }
    }
}
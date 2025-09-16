using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QuickPoll.Core.Entities;
using QuickPoll.Core.Interfaces;
using QuickPoll.Core.Services;

namespace QuickPoll.Web.Pages;

public class PollModel : PageModel
{
    private readonly IPollService _pollService;
    private readonly IWebHostEnvironment _env;

    public PollModel(IPollService pollService, IWebHostEnvironment env)
    {
        _pollService = pollService;
        _env = env;
    }

    public Poll? Poll { get; private set; }
    public bool HasVoted { get; private set; }

    [BindProperty]
    public string Id { get; set; } = string.Empty;

    public async Task<IActionResult> OnGetAsync(string id)
    {
        Id = id;
        Poll = await _pollService.GetPollByIdAsync(id);

        if (Poll == null)
        {
            return Page();
        }

        // 페이지 로드 시 기본값을 false로 설정
        // JavaScript에서 탭 ID와 함께 POST 요청으로 실제 상태를 확인할 예정
        HasVoted = false;

        return Page();
    }

    public async Task<IActionResult> OnPostVoteAsync(string id, int optionIndex)
    {
        Id = id;
        Poll = await _pollService.GetPollByIdAsync(id);

        if (Poll == null)
        {
            return NotFound();
        }

        var voterHash = GenerateVoterHash();

        var success = await _pollService.SubmitVoteAsync(id, optionIndex, voterHash);

        if (!success)
        {
            return BadRequest("Unable to submit vote");
        }

        // Get updated poll data
        Poll = await _pollService.GetPollByIdAsync(id);
        HasVoted = true;

        // Return partial view for HTMX
        return Partial("_PollResults", Poll);
    }

    private string GenerateVoterHash(string? tabId = null)
    {
        if (_env.IsDevelopment() && !string.IsNullOrEmpty(tabId))
        {
            // Development: Use tab ID for per-tab voting
            return PollService.GenerateVoterHashForDevelopment(tabId);
        }
        else
        {
            // Production: Use IP + UserAgent for security
            var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
            var userAgent = HttpContext.Request.Headers.UserAgent.ToString();
            return PollService.GenerateVoterHash(ipAddress, userAgent);
        }
    }
}
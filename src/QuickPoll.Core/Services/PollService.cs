using QuickPoll.Core.Entities;
using QuickPoll.Core.Interfaces;
using System.Security.Cryptography;
using System.Text;

namespace QuickPoll.Core.Services;

public class PollService : IPollService
{
    private readonly IPollRepository _pollRepository;

    public PollService(IPollRepository pollRepository)
    {
        _pollRepository = pollRepository;
    }

    public async Task<Poll?> GetPollByIdAsync(string id)
    {
        return await _pollRepository.GetByIdAsync(id);
    }

    public async Task<string> CreatePollAsync(string title, IEnumerable<string> options)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("Poll title cannot be empty", nameof(title));

        var optionsList = options.ToList();
        if (optionsList.Count < 2)
            throw new ArgumentException("Poll must have at least 2 options", nameof(options));

        if (optionsList.Any(string.IsNullOrWhiteSpace))
            throw new ArgumentException("Poll options cannot be empty", nameof(options));

        if (title.Length > 200)
            throw new ArgumentException("Poll title cannot exceed 200 characters", nameof(title));

        var poll = new Poll(string.Empty, title.Trim(), optionsList.Select(o => o.Trim()));

        return await _pollRepository.CreateAsync(poll);
    }

    public async Task<bool> SubmitVoteAsync(string pollId, int optionIndex, string voterHash)
    {
        if (string.IsNullOrWhiteSpace(pollId))
            return false;

        if (string.IsNullOrWhiteSpace(voterHash))
            return false;

        // Check if user has already voted
        if (await _pollRepository.HasVotedAsync(pollId, voterHash))
            return false;

        // Get the poll
        var poll = await _pollRepository.GetByIdAsync(pollId);
        if (poll == null || !poll.IsActive)
            return false;

        // Validate option index
        if (optionIndex < 0 || optionIndex >= poll.Options.Count)
            return false;

        // Create vote record
        var vote = new Vote(string.Empty, pollId, optionIndex, voterHash);
        await _pollRepository.AddVoteAsync(vote);

        // Update poll statistics
        poll.Options[optionIndex].Votes++;
        poll.TotalVotes++;
        poll.LastVoteAt = DateTime.UtcNow;

        await _pollRepository.UpdateAsync(poll);

        // Record that this voter has voted
        await _pollRepository.RecordVoterAsync(pollId, voterHash);

        return true;
    }

    public async Task<IEnumerable<Poll>> GetRecentPollsAsync(int count = 10)
    {
        if (count <= 0)
            count = 10;

        if (count > 50) // Limit to prevent abuse
            count = 50;

        return await _pollRepository.GetRecentAsync(count);
    }

    public async Task<IEnumerable<Poll>> GetTrendingPollsAsync(int count = 10)
    {
        if (count <= 0)
            count = 10;

        if (count > 50) // Limit to prevent abuse
            count = 50;

        return await _pollRepository.GetTrendingAsync(count);
    }

    public async Task<bool> HasVotedAsync(string pollId, string voterHash)
    {
        if (string.IsNullOrWhiteSpace(pollId) || string.IsNullOrWhiteSpace(voterHash))
            return true; // Consider as voted to prevent voting

        return await _pollRepository.HasVotedAsync(pollId, voterHash);
    }

    public static string GenerateVoterHash(string ipAddress, string userAgent)
    {
        // Simple hash generation for voter identification
        // In production, you might want to include additional factors like session ID
        var input = $"{ipAddress}:{userAgent}";
        var inputBytes = Encoding.UTF8.GetBytes(input);
        var hashBytes = SHA256.HashData(inputBytes);
        return Convert.ToBase64String(hashBytes);
    }

    public static string GenerateVoterHashForDevelopment(string tabId)
    {
        // For development: use tab ID for per-tab voting
        // This allows multiple tabs to vote independently
        if (string.IsNullOrEmpty(tabId))
        {
            // Fallback to timestamp if no tab ID provided
            tabId = $"fallback_{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}";
        }

        var inputBytes = Encoding.UTF8.GetBytes(tabId);
        var hashBytes = SHA256.HashData(inputBytes);
        return Convert.ToBase64String(hashBytes);
    }
}
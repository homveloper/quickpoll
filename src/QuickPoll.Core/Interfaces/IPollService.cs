using QuickPoll.Core.Entities;

namespace QuickPoll.Core.Interfaces;

public interface IPollService
{
    Task<Poll?> GetPollByIdAsync(string id);
    Task<string> CreatePollAsync(string title, IEnumerable<string> options);
    Task<bool> SubmitVoteAsync(string pollId, int optionIndex, string voterHash);
    Task<IEnumerable<Poll>> GetRecentPollsAsync(int count = 10);
    Task<IEnumerable<Poll>> GetTrendingPollsAsync(int count = 10);
    Task<bool> HasVotedAsync(string pollId, string voterHash);
}
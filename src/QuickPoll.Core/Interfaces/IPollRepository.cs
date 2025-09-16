using QuickPoll.Core.Entities;

namespace QuickPoll.Core.Interfaces;

public interface IPollRepository
{
    Task<Poll?> GetByIdAsync(string id);
    Task<string> CreateAsync(Poll poll);
    Task UpdateAsync(Poll poll);
    Task<bool> DeleteAsync(string id);
    Task<IEnumerable<Poll>> GetRecentAsync(int count = 10);
    Task<IEnumerable<Poll>> GetTrendingAsync(int count = 10);
    Task<bool> HasVotedAsync(string pollId, string voterHash);
    Task AddVoteAsync(Vote vote);
    Task RecordVoterAsync(string pollId, string voterHash);
}
using QuickPoll.Core.Entities;
using QuickPoll.Core.Interfaces;
using StackExchange.Redis;
using System.Text.Json;

namespace QuickPoll.Infrastructure.Data;

public class RedisPollRepository : IPollRepository
{
    private readonly IDatabase _database;
    private readonly JsonSerializerOptions _jsonOptions;

    public RedisPollRepository(IConnectionMultiplexer connectionMultiplexer)
    {
        _database = connectionMultiplexer.GetDatabase();
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = false
        };
    }

    public async Task<Poll?> GetByIdAsync(string id)
    {
        var pollJson = await _database.StringGetAsync($"poll:{id}");
        if (!pollJson.HasValue)
            return null;

        return JsonSerializer.Deserialize<Poll>(pollJson!, _jsonOptions);
    }

    public async Task<string> CreateAsync(Poll poll)
    {
        if (string.IsNullOrEmpty(poll.Id))
        {
            poll.Id = GenerateUlid();
        }

        var pollJson = JsonSerializer.Serialize(poll, _jsonOptions);

        // Store poll
        await _database.StringSetAsync($"poll:{poll.Id}", pollJson);

        // Add to recent polls feed
        await _database.SortedSetAddAsync("polls:recent", poll.Id, poll.CreatedAt.Ticks);

        // Add to trending polls feed (initially with 0 score)
        await _database.SortedSetAddAsync("polls:trending", poll.Id, 0);

        return poll.Id;
    }

    public async Task UpdateAsync(Poll poll)
    {
        var pollJson = JsonSerializer.Serialize(poll, _jsonOptions);
        await _database.StringSetAsync($"poll:{poll.Id}", pollJson);

        // Update trending score based on total votes and recency
        var trendingScore = CalculateTrendingScore(poll);
        await _database.SortedSetAddAsync("polls:trending", poll.Id, trendingScore);
    }

    public async Task<bool> DeleteAsync(string id)
    {
        var batch = _database.CreateBatch();

        // Remove poll data
        var deleteTask = batch.KeyDeleteAsync($"poll:{id}");

        // Remove from feeds
        var removeRecentTask = batch.SortedSetRemoveAsync("polls:recent", id);
        var removeTrendingTask = batch.SortedSetRemoveAsync("polls:trending", id);

        // Remove voters set
        var removeVotersTask = batch.KeyDeleteAsync($"poll:voters:{id}");

        batch.Execute();

        await deleteTask;
        await removeRecentTask;
        await removeTrendingTask;
        await removeVotersTask;

        return await deleteTask;
    }

    public async Task<IEnumerable<Poll>> GetRecentAsync(int count = 10)
    {
        var pollIds = await _database.SortedSetRangeByRankAsync("polls:recent", 0, count - 1, Order.Descending);
        var polls = new List<Poll>();

        foreach (var pollId in pollIds)
        {
            var poll = await GetByIdAsync(pollId!);
            if (poll != null)
                polls.Add(poll);
        }

        return polls;
    }

    public async Task<IEnumerable<Poll>> GetTrendingAsync(int count = 10)
    {
        var pollIds = await _database.SortedSetRangeByRankAsync("polls:trending", 0, count - 1, Order.Descending);
        var polls = new List<Poll>();

        foreach (var pollId in pollIds)
        {
            var poll = await GetByIdAsync(pollId!);
            if (poll != null)
                polls.Add(poll);
        }

        return polls;
    }

    public async Task<bool> HasVotedAsync(string pollId, string voterHash)
    {
        return await _database.SetContainsAsync($"poll:voters:{pollId}", voterHash);
    }

    public async Task AddVoteAsync(Vote vote)
    {
        if (string.IsNullOrEmpty(vote.Id))
        {
            vote.Id = GenerateUlid();
        }

        var voteJson = JsonSerializer.Serialize(vote, _jsonOptions);
        await _database.StringSetAsync($"vote:{vote.Id}", voteJson);
    }

    public async Task RecordVoterAsync(string pollId, string voterHash)
    {
        await _database.SetAddAsync($"poll:voters:{pollId}", voterHash);
    }

    private static string GenerateUlid()
    {
        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var random = new Random();
        var randomBytes = new byte[10];
        random.NextBytes(randomBytes);

        var ulid = Convert.ToString(timestamp, 16).PadLeft(12, '0') +
                   Convert.ToHexString(randomBytes).ToLower();

        return ulid[..26]; // ULID should be 26 characters
    }

    private static double CalculateTrendingScore(Poll poll)
    {
        // Simple trending algorithm: vote count weighted by recency
        var hoursAge = (DateTime.UtcNow - poll.CreatedAt).TotalHours;
        var timeDecay = Math.Max(0, 1 - (hoursAge / 168)); // Decay over a week

        return poll.TotalVotes * timeDecay;
    }
}
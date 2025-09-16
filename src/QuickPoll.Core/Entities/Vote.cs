namespace QuickPoll.Core.Entities;

public class Vote
{
    public string Id { get; set; } = string.Empty;
    public string PollId { get; set; } = string.Empty;
    public int OptionIndex { get; set; }
    public string VoterHash { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }

    public Vote()
    {
        CreatedAt = DateTime.UtcNow;
    }

    public Vote(string id, string pollId, int optionIndex, string voterHash) : this()
    {
        Id = id;
        PollId = pollId;
        OptionIndex = optionIndex;
        VoterHash = voterHash;
    }
}
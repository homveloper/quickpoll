namespace QuickPoll.Core.Entities;

public class Poll
{
    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public List<PollOption> Options { get; set; } = new();
    public int TotalVotes { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    public DateTime LastVoteAt { get; set; }

    public Poll()
    {
        CreatedAt = DateTime.UtcNow;
        LastVoteAt = DateTime.UtcNow;
    }

    public Poll(string id, string title, IEnumerable<string> optionTexts) : this()
    {
        Id = id;
        Title = title;
        Options = optionTexts.Select(text => new PollOption { Text = text, Votes = 0 }).ToList();
    }
}

public class PollOption
{
    public string Text { get; set; } = string.Empty;
    public int Votes { get; set; }
}
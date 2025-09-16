using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using QuickPoll.Core.Interfaces;
using System.Text;
using System.Text.Json;

namespace QuickPoll.UnitTests.IntegrationTests;

public class PollFlowTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public PollFlowTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
        _client = _factory.CreateClient();
    }

    [Fact]
    public async Task PollCreationFlow_ShouldCreatePollSuccessfully()
    {
        // This test will initially fail because the Create page doesn't exist yet

        // Act - GET Create page
        var createPageResponse = await _client.GetAsync("/Create");

        // Assert - Should get Create page successfully
        createPageResponse.EnsureSuccessStatusCode();
        var createPageContent = await createPageResponse.Content.ReadAsStringAsync();
        Assert.Contains("Create Poll", createPageContent);

        // Act - POST poll creation
        var formData = new FormUrlEncodedContent(new[]
        {
            new KeyValuePair<string, string>("Title", "Integration Test Poll"),
            new KeyValuePair<string, string>("Options[0]", "Option A"),
            new KeyValuePair<string, string>("Options[1]", "Option B"),
            new KeyValuePair<string, string>("Options[2]", "Option C")
        });

        var createResponse = await _client.PostAsync("/Create", formData);

        // Assert - Should redirect to poll page
        Assert.Equal(System.Net.HttpStatusCode.Redirect, createResponse.StatusCode);

        var location = createResponse.Headers.Location?.ToString();
        Assert.NotNull(location);
        Assert.StartsWith("/Poll/", location);
    }

    [Fact]
    public async Task VotingFlow_ShouldAllowVotingOnPoll()
    {
        // This test will initially fail because the voting functionality doesn't exist yet

        // Arrange - First create a poll through the service
        using var scope = _factory.Services.CreateScope();
        var pollService = scope.ServiceProvider.GetRequiredService<IPollService>();
        var pollId = await pollService.CreatePollAsync("Test Voting Poll", new[] { "Yes", "No", "Maybe" });

        // Act - GET poll page
        var pollPageResponse = await _client.GetAsync($"/Poll/{pollId}");

        // Assert - Should get poll page successfully
        pollPageResponse.EnsureSuccessStatusCode();
        var pollPageContent = await pollPageResponse.Content.ReadAsStringAsync();
        Assert.Contains("Test Voting Poll", pollPageContent);
        Assert.Contains("Yes", pollPageContent);
        Assert.Contains("No", pollPageContent);
        Assert.Contains("Maybe", pollPageContent);

        // Act - Submit vote via HTMX
        var voteData = new FormUrlEncodedContent(new[]
        {
            new KeyValuePair<string, string>("optionIndex", "0"),
            new KeyValuePair<string, string>("voterHash", "test-voter-hash")
        });

        var voteResponse = await _client.PostAsync($"/Poll/{pollId}/Vote", voteData);

        // Assert - Should return partial view with updated results
        voteResponse.EnsureSuccessStatusCode();
        var voteContent = await voteResponse.Content.ReadAsStringAsync();
        Assert.Contains("1", voteContent); // Vote count should be updated
    }

    [Fact]
    public async Task FeedDisplay_ShouldShowRecentPolls()
    {
        // This test will initially fail because the feed display doesn't exist yet

        // Arrange - Create some test polls
        using var scope = _factory.Services.CreateScope();
        var pollService = scope.ServiceProvider.GetRequiredService<IPollService>();

        await pollService.CreatePollAsync("Recent Poll 1", new[] { "A", "B" });
        await pollService.CreatePollAsync("Recent Poll 2", new[] { "X", "Y" });
        await pollService.CreatePollAsync("Recent Poll 3", new[] { "1", "2" });

        // Act - GET home page
        var response = await _client.GetAsync("/");

        // Assert - Should show recent polls
        response.EnsureSuccessStatusCode();
        var content = await response.Content.ReadAsStringAsync();

        Assert.Contains("Recent Poll 1", content);
        Assert.Contains("Recent Poll 2", content);
        Assert.Contains("Recent Poll 3", content);
        Assert.Contains("Recent Polls", content);
    }
}
using Moq;
using QuickPoll.Core.Entities;
using QuickPoll.Core.Interfaces;
using QuickPoll.Core.Services;

namespace QuickPoll.UnitTests.ServiceTests;

public class PollServiceTests
{
    private readonly Mock<IPollRepository> _mockRepository;
    private readonly PollService _pollService;

    public PollServiceTests()
    {
        _mockRepository = new Mock<IPollRepository>();
        _pollService = new PollService(_mockRepository.Object);
    }

    [Fact]
    public async Task CreatePollAsync_WithValidInput_ShouldReturnPollId()
    {
        // Arrange
        var title = "Test Poll";
        var options = new[] { "Option 1", "Option 2" };
        var expectedId = "test-poll-id";

        _mockRepository.Setup(r => r.CreateAsync(It.IsAny<Poll>()))
                      .ReturnsAsync(expectedId);

        // Act
        var result = await _pollService.CreatePollAsync(title, options);

        // Assert
        Assert.Equal(expectedId, result);
        _mockRepository.Verify(r => r.CreateAsync(It.Is<Poll>(p =>
            p.Title == title &&
            p.Options.Count == 2 &&
            p.IsActive == true)), Times.Once);
    }

    [Fact]
    public async Task CreatePollAsync_WithEmptyTitle_ShouldThrowArgumentException()
    {
        // Arrange
        var title = "";
        var options = new[] { "Option 1", "Option 2" };

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _pollService.CreatePollAsync(title, options));
    }

    [Fact]
    public async Task CreatePollAsync_WithLessThanTwoOptions_ShouldThrowArgumentException()
    {
        // Arrange
        var title = "Test Poll";
        var options = new[] { "Option 1" };

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _pollService.CreatePollAsync(title, options));
    }

    [Fact]
    public async Task SubmitVoteAsync_WithValidInput_ShouldReturnTrue()
    {
        // Arrange
        var pollId = "test-poll-id";
        var optionIndex = 0;
        var voterHash = "voter-hash";
        var existingPoll = new Poll(pollId, "Test Poll", new[] { "Option 1", "Option 2" });

        _mockRepository.Setup(r => r.GetByIdAsync(pollId))
                      .ReturnsAsync(existingPoll);
        _mockRepository.Setup(r => r.HasVotedAsync(pollId, voterHash))
                      .ReturnsAsync(false);

        // Act
        var result = await _pollService.SubmitVoteAsync(pollId, optionIndex, voterHash);

        // Assert
        Assert.True(result);
        _mockRepository.Verify(r => r.AddVoteAsync(It.IsAny<Vote>()), Times.Once);
        _mockRepository.Verify(r => r.UpdateAsync(It.IsAny<Poll>()), Times.Once);
        _mockRepository.Verify(r => r.RecordVoterAsync(pollId, voterHash), Times.Once);
    }

    [Fact]
    public async Task SubmitVoteAsync_WhenAlreadyVoted_ShouldReturnFalse()
    {
        // Arrange
        var pollId = "test-poll-id";
        var optionIndex = 0;
        var voterHash = "voter-hash";

        _mockRepository.Setup(r => r.HasVotedAsync(pollId, voterHash))
                      .ReturnsAsync(true);

        // Act
        var result = await _pollService.SubmitVoteAsync(pollId, optionIndex, voterHash);

        // Assert
        Assert.False(result);
        _mockRepository.Verify(r => r.AddVoteAsync(It.IsAny<Vote>()), Times.Never);
    }

    [Fact]
    public async Task SubmitVoteAsync_WithInvalidPoll_ShouldReturnFalse()
    {
        // Arrange
        var pollId = "nonexistent-poll";
        var optionIndex = 0;
        var voterHash = "voter-hash";

        _mockRepository.Setup(r => r.GetByIdAsync(pollId))
                      .ReturnsAsync((Poll?)null);
        _mockRepository.Setup(r => r.HasVotedAsync(pollId, voterHash))
                      .ReturnsAsync(false);

        // Act
        var result = await _pollService.SubmitVoteAsync(pollId, optionIndex, voterHash);

        // Assert
        Assert.False(result);
        _mockRepository.Verify(r => r.AddVoteAsync(It.IsAny<Vote>()), Times.Never);
    }

    [Fact]
    public async Task SubmitVoteAsync_WithInvalidOptionIndex_ShouldReturnFalse()
    {
        // Arrange
        var pollId = "test-poll-id";
        var optionIndex = 5; // Invalid index
        var voterHash = "voter-hash";
        var existingPoll = new Poll(pollId, "Test Poll", new[] { "Option 1", "Option 2" });

        _mockRepository.Setup(r => r.GetByIdAsync(pollId))
                      .ReturnsAsync(existingPoll);
        _mockRepository.Setup(r => r.HasVotedAsync(pollId, voterHash))
                      .ReturnsAsync(false);

        // Act
        var result = await _pollService.SubmitVoteAsync(pollId, optionIndex, voterHash);

        // Assert
        Assert.False(result);
        _mockRepository.Verify(r => r.AddVoteAsync(It.IsAny<Vote>()), Times.Never);
    }
}
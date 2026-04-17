using JiraMcpServer.Models;
using Xunit;
using FluentAssertions;
using Newtonsoft.Json;

namespace JiraMcpServer.Tests.Models;

public class JiraSprintTests
{
    [Fact]
    public void JiraSprint_Serialization_ShouldWork()
    {
        // Arrange
        var sprint = new JiraSprint
        {
            Id = 1,
            Name = "Sprint 1",
            State = "active",
            StartDate = new DateTime(2024, 1, 1),
            EndDate = new DateTime(2024, 1, 14),
            Goal = "Complete user stories"
        };

        // Act
        var json = JsonConvert.SerializeObject(sprint);
        var deserialized = JsonConvert.DeserializeObject<JiraSprint>(json);

        // Assert
        deserialized.Should().NotBeNull();
        deserialized!.Id.Should().Be(1);
        deserialized.Name.Should().Be("Sprint 1");
        deserialized.State.Should().Be("active");
        deserialized.Goal.Should().Be("Complete user stories");
    }

    [Fact]
    public void JiraSprint_Deserialization_WithNullDates_ShouldWork()
    {
        // Arrange
        var json = @"{
            ""id"": 2,
            ""name"": ""Future Sprint"",
            ""state"": ""future"",
            ""startDate"": null,
            ""endDate"": null,
            ""completeDate"": null,
            ""goal"": null
        }";

        // Act
        var sprint = JsonConvert.DeserializeObject<JiraSprint>(json);

        // Assert
        sprint.Should().NotBeNull();
        sprint!.Id.Should().Be(2);
        sprint.Name.Should().Be("Future Sprint");
        sprint.StartDate.Should().BeNull();
        sprint.EndDate.Should().BeNull();
        sprint.Goal.Should().BeNull();
    }

    [Fact]
    public void JiraBoard_Deserialization_ShouldWork()
    {
        // Arrange
        var json = @"{
            ""id"": 5,
            ""name"": ""My Board"",
            ""type"": ""scrum""
        }";

        // Act
        var board = JsonConvert.DeserializeObject<JiraBoard>(json);

        // Assert
        board.Should().NotBeNull();
        board!.Id.Should().Be(5);
        board.Name.Should().Be("My Board");
        board.Type.Should().Be("scrum");
    }
}

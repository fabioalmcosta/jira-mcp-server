using JiraMcpServer.Models;
using Xunit;
using FluentAssertions;
using Newtonsoft.Json;

namespace JiraMcpServer.Tests.Models;

public class JiraWorklogTests
{
    [Fact]
    public void JiraWorklog_Deserialization_ShouldWork()
    {
        // Arrange
        var json = @"{
            ""id"": ""10001"",
            ""author"": {
                ""accountId"": ""user123"",
                ""displayName"": ""Bob Developer""
            },
            ""timeSpent"": ""2h 30m"",
            ""timeSpentSeconds"": 9000,
            ""created"": ""2024-01-01T10:00:00.000+0000"",
            ""updated"": ""2024-01-01T10:05:00.000+0000"",
            ""started"": ""2024-01-01T08:00:00.000+0000"",
            ""comment"": ""Worked on feature X""
        }";

        // Act
        var worklog = JsonConvert.DeserializeObject<JiraWorklog>(json);

        // Assert
        worklog.Should().NotBeNull();
        worklog!.Id.Should().Be("10001");
        worklog.TimeSpent.Should().Be("2h 30m");
        worklog.TimeSpentSeconds.Should().Be(9000);
        worklog.Author?.DisplayName.Should().Be("Bob Developer");
        worklog.Comment.Should().Be("Worked on feature X");
    }

    [Fact]
    public void JiraWorklogList_Deserialization_ShouldWork()
    {
        // Arrange
        var json = @"{
            ""worklogs"": [
                {
                    ""id"": ""1"",
                    ""timeSpent"": ""1h"",
                    ""timeSpentSeconds"": 3600,
                    ""created"": ""2024-01-01T10:00:00.000+0000"",
                    ""updated"": ""2024-01-01T10:00:00.000+0000"",
                    ""started"": ""2024-01-01T09:00:00.000+0000""
                },
                {
                    ""id"": ""2"",
                    ""timeSpent"": ""2h"",
                    ""timeSpentSeconds"": 7200,
                    ""created"": ""2024-01-02T10:00:00.000+0000"",
                    ""updated"": ""2024-01-02T10:00:00.000+0000"",
                    ""started"": ""2024-01-02T09:00:00.000+0000""
                }
            ],
            ""total"": 2
        }";

        // Act
        var worklogList = JsonConvert.DeserializeObject<JiraWorklogList>(json);

        // Assert
        worklogList.Should().NotBeNull();
        worklogList!.Total.Should().Be(2);
        worklogList.Worklogs.Should().HaveCount(2);
        worklogList.Worklogs[0].TimeSpentSeconds.Should().Be(3600);
        worklogList.Worklogs[1].TimeSpentSeconds.Should().Be(7200);
    }
}

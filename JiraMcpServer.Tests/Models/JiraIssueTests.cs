using JiraMcpServer.Models;
using Xunit;
using FluentAssertions;
using Newtonsoft.Json;

namespace JiraMcpServer.Tests.Models;

public class JiraIssueTests
{
    [Fact]
    public void JiraIssue_Serialization_ShouldWork()
    {
        // Arrange - build via JSON to exercise the ADF deserialization pipeline
        var json = @"{
            ""key"": ""PROJ-123"",
            ""fields"": {
                ""summary"": ""Test Issue"",
                ""description"": ""Test Description"",
                ""status"": { ""name"": ""In Progress"" },
                ""priority"": { ""name"": ""High"" },
                ""created"": ""2024-01-01T00:00:00.000+0000"",
                ""updated"": ""2024-01-02T00:00:00.000+0000""
            }
        }";
        var issue = JsonConvert.DeserializeObject<JiraIssue>(json)!;

        // Act
        var serialized = JsonConvert.SerializeObject(issue);
        var deserialized = JsonConvert.DeserializeObject<JiraIssue>(serialized);

        // Assert
        deserialized.Should().NotBeNull();
        deserialized!.Key.Should().Be("PROJ-123");
        deserialized.Fields.Summary.Should().Be("Test Issue");
        deserialized.Fields.Description.Should().Be("Test Description");
        deserialized.Fields.Status?.Name.Should().Be("In Progress");
    }

    [Fact]
    public void JiraIssue_Deserialization_FromRealJson_ShouldWork()
    {
        // Arrange
        var json = @"{
            ""key"": ""PROJ-456"",
            ""fields"": {
                ""summary"": ""Bug Fix"",
                ""description"": ""Fix critical bug"",
                ""status"": {
                    ""name"": ""Done"",
                    ""statusCategory"": {
                        ""key"": ""done"",
                        ""name"": ""Done""
                    }
                },
                ""assignee"": {
                    ""accountId"": ""123"",
                    ""displayName"": ""John Doe"",
                    ""emailAddress"": ""john@example.com""
                },
                ""priority"": {
                    ""name"": ""Medium""
                },
                ""created"": ""2024-01-01T10:00:00.000+0000"",
                ""updated"": ""2024-01-02T11:00:00.000+0000""
            }
        }";

        // Act
        var issue = JsonConvert.DeserializeObject<JiraIssue>(json);

        // Assert
        issue.Should().NotBeNull();
        issue!.Key.Should().Be("PROJ-456");
        issue.Fields.Summary.Should().Be("Bug Fix");
        issue.Fields.Status?.Name.Should().Be("Done");
        issue.Fields.Assignee?.DisplayName.Should().Be("John Doe");
    }

    [Fact]
    public void JiraTimeTracking_Deserialization_ShouldWork()
    {
        // Arrange
        var json = @"{
            ""originalEstimate"": ""3h"",
            ""remainingEstimate"": ""1h"",
            ""timeSpent"": ""2h"",
            ""originalEstimateSeconds"": 10800,
            ""remainingEstimateSeconds"": 3600,
            ""timeSpentSeconds"": 7200
        }";

        // Act
        var timeTracking = JsonConvert.DeserializeObject<JiraTimeTracking>(json);

        // Assert
        timeTracking.Should().NotBeNull();
        timeTracking!.OriginalEstimate.Should().Be("3h");
        timeTracking.TimeSpent.Should().Be("2h");
        timeTracking.TimeSpentSeconds.Should().Be(7200);
    }

    [Fact]
    public void JiraComment_Deserialization_PlainString_ShouldWork()
    {
        // Arrange - plain string body (API v2 format)
        var json = @"{
            ""id"": ""12345"",
            ""body"": ""This is a comment"",
            ""author"": {
                ""accountId"": ""abc123"",
                ""displayName"": ""Jane Smith""
            },
            ""created"": ""2024-01-01T10:00:00.000+0000"",
            ""updated"": ""2024-01-01T11:00:00.000+0000""
        }";

        // Act
        var comment = JsonConvert.DeserializeObject<JiraComment>(json);

        // Assert
        comment.Should().NotBeNull();
        comment!.Id.Should().Be("12345");
        comment.Body.Should().Be("This is a comment");
        comment.Author?.DisplayName.Should().Be("Jane Smith");
    }

    [Fact]
    public void JiraComment_Deserialization_AdfFormat_ShouldWork()
    {
        // Arrange - ADF object body (API v3 format)
        var json = @"{
            ""id"": ""67890"",
            ""body"": {
                ""type"": ""doc"",
                ""version"": 1,
                ""content"": [
                    {
                        ""type"": ""paragraph"",
                        ""content"": [
                            { ""type"": ""text"", ""text"": ""Hello from ADF"" }
                        ]
                    }
                ]
            },
            ""author"": {
                ""accountId"": ""abc123"",
                ""displayName"": ""Jane Smith""
            },
            ""created"": ""2024-01-01T10:00:00.000+0000"",
            ""updated"": ""2024-01-01T11:00:00.000+0000""
        }";

        // Act
        var comment = JsonConvert.DeserializeObject<JiraComment>(json);

        // Assert
        comment.Should().NotBeNull();
        comment!.Id.Should().Be("67890");
        comment.Body.Should().Be("Hello from ADF");
    }

    [Fact]
    public void JiraIssue_Description_AdfFormat_ShouldExtractText()
    {
        // Arrange - description as ADF object (API v3 format)
        var json = @"{
            ""key"": ""PROJ-789"",
            ""fields"": {
                ""summary"": ""ADF Test"",
                ""description"": {
                    ""type"": ""doc"",
                    ""version"": 1,
                    ""content"": [
                        {
                            ""type"": ""paragraph"",
                            ""content"": [
                                { ""type"": ""text"", ""text"": ""First paragraph"" }
                            ]
                        },
                        {
                            ""type"": ""paragraph"",
                            ""content"": [
                                { ""type"": ""text"", ""text"": ""Second paragraph"" }
                            ]
                        }
                    ]
                }
            }
        }";

        // Act
        var issue = JsonConvert.DeserializeObject<JiraIssue>(json);

        // Assert
        issue.Should().NotBeNull();
        issue!.Fields.Description.Should().Contain("First paragraph");
        issue.Fields.Description.Should().Contain("Second paragraph");
    }
}

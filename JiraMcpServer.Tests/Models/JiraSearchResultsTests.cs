using JiraMcpServer.Models;
using Xunit;
using FluentAssertions;
using Newtonsoft.Json;

namespace JiraMcpServer.Tests.Models;

public class JiraSearchResultsTests
{
    [Fact]
    public void JiraSearchResults_Deserialization_ShouldWork()
    {
        // Arrange
        var json = @"{
            ""startAt"": 0,
            ""maxResults"": 50,
            ""total"": 2,
            ""issues"": [
                {
                    ""key"": ""PROJ-1"",
                    ""fields"": {
                        ""summary"": ""First Issue"",
                        ""created"": ""2024-01-01T10:00:00.000+0000"",
                        ""updated"": ""2024-01-01T10:00:00.000+0000""
                    }
                },
                {
                    ""key"": ""PROJ-2"",
                    ""fields"": {
                        ""summary"": ""Second Issue"",
                        ""created"": ""2024-01-02T10:00:00.000+0000"",
                        ""updated"": ""2024-01-02T10:00:00.000+0000""
                    }
                }
            ]
        }";

        // Act
        var results = JsonConvert.DeserializeObject<JiraSearchResults>(json);

        // Assert
        results.Should().NotBeNull();
        results!.Total.Should().Be(2);
        results.StartAt.Should().Be(0);
        results.MaxResults.Should().Be(50);
        results.Issues.Should().HaveCount(2);
        results.Issues[0].Key.Should().Be("PROJ-1");
        results.Issues[1].Key.Should().Be("PROJ-2");
    }

    [Fact]
    public void JiraSearchResults_EmptyResults_ShouldWork()
    {
        // Arrange
        var json = @"{
            ""startAt"": 0,
            ""maxResults"": 50,
            ""total"": 0,
            ""issues"": []
        }";

        // Act
        var results = JsonConvert.DeserializeObject<JiraSearchResults>(json);

        // Assert
        results.Should().NotBeNull();
        results!.Total.Should().Be(0);
        results.Issues.Should().BeEmpty();
    }
}

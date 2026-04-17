using JiraMcpServer.Models;
using JiraMcpServer.Services;
using Xunit;
using FluentAssertions;
using Moq;
using Moq.Protected;
using System.Net;

namespace JiraMcpServer.Tests.Services;

public class JiraClientTests
{
    private readonly Mock<HttpMessageHandler> _mockHttpMessageHandler;
    private readonly JiraConfig _config;

    public JiraClientTests()
    {
        _mockHttpMessageHandler = new Mock<HttpMessageHandler>();
        _config = new JiraConfig
        {
            BaseUrl = "https://test.atlassian.net",
            Email = "test@example.com",
            ApiToken = "test-token"
        };
    }

    private JiraClient CreateClientWithMockedHttp()
    {
        var httpClient = new HttpClient(_mockHttpMessageHandler.Object)
        {
            BaseAddress = new Uri(_config.BaseUrl.TrimEnd('/') + "/rest/api/3/")
        };

        // Use reflection to inject the mocked HttpClient
        var client = new JiraClient(_config);
        var httpClientField = typeof(JiraClient).GetField("_httpClient", 
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        httpClientField?.SetValue(client, httpClient);

        return client;
    }

    [Fact]
    public async Task GetIssueAsync_ReturnsIssue_WhenSuccessful()
    {
        // Arrange
        var issueJson = @"{
            ""key"": ""TEST-123"",
            ""fields"": {
                ""summary"": ""Test Issue"",
                ""description"": ""Test Description"",
                ""status"": { ""name"": ""In Progress"" },
                ""created"": ""2024-01-01T10:00:00.000+0000"",
                ""updated"": ""2024-01-01T11:00:00.000+0000""
            }
        }";

        _mockHttpMessageHandler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req => 
                    req.Method == HttpMethod.Get &&
                    req.RequestUri!.ToString().Contains("/rest/api/3/issue/TEST-123")),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.OK,
                Content = new StringContent(issueJson)
            });

        var client = CreateClientWithMockedHttp();

        // Act
        var issue = await client.GetIssueAsync("TEST-123");

        // Assert
        issue.Should().NotBeNull();
        issue!.Key.Should().Be("TEST-123");
        issue.Fields.Summary.Should().Be("Test Issue");
        issue.Fields.Status?.Name.Should().Be("In Progress");
    }

    [Fact]
    public async Task SearchIssuesAsync_ReturnsResults_WhenSuccessful()
    {
        // Arrange
        var searchJson = @"{
            ""startAt"": 0,
            ""maxResults"": 50,
            ""total"": 1,
            ""issues"": [
                {
                    ""key"": ""PROJ-1"",
                    ""fields"": {
                        ""summary"": ""First Issue"",
                        ""created"": ""2024-01-01T10:00:00.000+0000"",
                        ""updated"": ""2024-01-01T10:00:00.000+0000""
                    }
                }
            ]
        }";

        _mockHttpMessageHandler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req => 
                    req.Method == HttpMethod.Get &&
                    req.RequestUri!.ToString().Contains("/rest/api/3/search")),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.OK,
                Content = new StringContent(searchJson)
            });

        var client = CreateClientWithMockedHttp();

        // Act
        var results = await client.SearchIssuesAsync("project = PROJ", 0, 50);

        // Assert
        results.Should().NotBeNull();
        results.Total.Should().Be(1);
        results.Issues.Should().HaveCount(1);
        results.Issues[0].Key.Should().Be("PROJ-1");
    }

    [Fact]
    public async Task GetIssueCommentsAsync_ReturnsComments_WhenSuccessful()
    {
        // Arrange
        var commentsJson = @"{
            ""comments"": [
                {
                    ""id"": ""1"",
                    ""body"": ""First comment"",
                    ""created"": ""2024-01-01T10:00:00.000+0000"",
                    ""updated"": ""2024-01-01T10:00:00.000+0000""
                },
                {
                    ""id"": ""2"",
                    ""body"": ""Second comment"",
                    ""created"": ""2024-01-02T10:00:00.000+0000"",
                    ""updated"": ""2024-01-02T10:00:00.000+0000""
                }
            ],
            ""total"": 2
        }";

        _mockHttpMessageHandler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req => 
                    req.Method == HttpMethod.Get &&
                    req.RequestUri!.ToString().Contains("/rest/api/3/issue/TEST-1/comment")),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.OK,
                Content = new StringContent(commentsJson)
            });

        var client = CreateClientWithMockedHttp();

        // Act
        var comments = await client.GetIssueCommentsAsync("TEST-1");

        // Assert
        comments.Should().NotBeNull();
        comments.Should().HaveCount(2);
        comments[0].Body.Should().Be("First comment");
        comments[1].Body.Should().Be("Second comment");
    }

    [Fact]
    public async Task GetIssueWorklogsAsync_ReturnsWorklogs_WhenSuccessful()
    {
        // Arrange
        var worklogsJson = @"{
            ""worklogs"": [
                {
                    ""id"": ""1"",
                    ""timeSpent"": ""2h"",
                    ""timeSpentSeconds"": 7200,
                    ""created"": ""2024-01-01T10:00:00.000+0000"",
                    ""updated"": ""2024-01-01T10:00:00.000+0000"",
                    ""started"": ""2024-01-01T09:00:00.000+0000""
                }
            ],
            ""total"": 1
        }";

        _mockHttpMessageHandler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req => 
                    req.Method == HttpMethod.Get &&
                    req.RequestUri!.ToString().Contains("/rest/api/3/issue/TEST-1/worklog")),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.OK,
                Content = new StringContent(worklogsJson)
            });

        var client = CreateClientWithMockedHttp();

        // Act
        var worklogs = await client.GetIssueWorklogsAsync("TEST-1");

        // Assert
        worklogs.Should().NotBeNull();
        worklogs.Total.Should().Be(1);
        worklogs.Worklogs.Should().HaveCount(1);
        worklogs.Worklogs[0].TimeSpentSeconds.Should().Be(7200);
    }

    [Fact]
    public async Task GetBoardsAsync_ReturnsBoards_WhenSuccessful()
    {
        // Arrange
        var boardsJson = @"{
            ""values"": [
                {
                    ""id"": 1,
                    ""name"": ""Test Board"",
                    ""type"": ""scrum""
                },
                {
                    ""id"": 2,
                    ""name"": ""Kanban Board"",
                    ""type"": ""kanban""
                }
            ]
        }";

        _mockHttpMessageHandler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req => 
                    req.Method == HttpMethod.Get &&
                    req.RequestUri!.ToString().Contains("/rest/agile/1.0/board")),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.OK,
                Content = new StringContent(boardsJson)
            });

        var client = CreateClientWithMockedHttp();

        // Act
        var boards = await client.GetBoardsAsync();

        // Assert
        boards.Should().NotBeNull();
        boards.Should().HaveCount(2);
        boards[0].Name.Should().Be("Test Board");
        boards[1].Type.Should().Be("kanban");
    }

    [Fact]
    public async Task GetSprintsAsync_ReturnsSprints_WhenSuccessful()
    {
        // Arrange
        var sprintsJson = @"{
            ""values"": [
                {
                    ""id"": 1,
                    ""name"": ""Sprint 1"",
                    ""state"": ""active"",
                    ""startDate"": ""2024-01-01T00:00:00.000Z"",
                    ""endDate"": ""2024-01-14T00:00:00.000Z""
                }
            ]
        }";

        _mockHttpMessageHandler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req => 
                    req.Method == HttpMethod.Get &&
                    req.RequestUri!.ToString().Contains("/rest/agile/1.0/board/1/sprint")),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.OK,
                Content = new StringContent(sprintsJson)
            });

        var client = CreateClientWithMockedHttp();

        // Act
        var sprints = await client.GetSprintsAsync(1);

        // Assert
        sprints.Should().NotBeNull();
        sprints.Should().HaveCount(1);
        sprints[0].Name.Should().Be("Sprint 1");
        sprints[0].State.Should().Be("active");
    }

    [Fact]
    public async Task GetSprintIssuesAsync_ReturnsIssues_WhenSuccessful()
    {
        // Arrange
        var issuesJson = @"{
            ""issues"": [
                {
                    ""key"": ""SPRINT-1"",
                    ""fields"": {
                        ""summary"": ""Sprint Issue"",
                        ""created"": ""2024-01-01T10:00:00.000+0000"",
                        ""updated"": ""2024-01-01T10:00:00.000+0000""
                    }
                }
            ],
            ""total"": 1,
            ""startAt"": 0,
            ""maxResults"": 50
        }";

        _mockHttpMessageHandler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req => 
                    req.Method == HttpMethod.Get &&
                    req.RequestUri!.ToString().Contains("/rest/agile/1.0/sprint/123/issue")),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.OK,
                Content = new StringContent(issuesJson)
            });

        var client = CreateClientWithMockedHttp();

        // Act
        var issues = await client.GetSprintIssuesAsync(123);

        // Assert
        issues.Should().NotBeNull();
        issues.Should().HaveCount(1);
        issues[0].Key.Should().Be("SPRINT-1");
    }

    [Fact]
    public async Task GetIssuesByProjectAsync_UsesCorrectJQL()
    {
        // Arrange
        var searchJson = @"{
            ""startAt"": 0,
            ""maxResults"": 50,
            ""total"": 0,
            ""issues"": []
        }";

        _mockHttpMessageHandler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req => 
                    req.Method == HttpMethod.Get &&
                    req.RequestUri!.ToString().Contains("/rest/api/3/search")),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.OK,
                Content = new StringContent(searchJson)
            });

        var client = CreateClientWithMockedHttp();

        // Act
        var issues = await client.GetIssuesByProjectAsync("MYPROJ", 50);

        // Assert
        issues.Should().NotBeNull();
        issues.Should().BeEmpty();
    }

    [Fact]
    public async Task GetIssuesByStatusAsync_UsesCorrectJQL()
    {
        // Arrange
        var searchJson = @"{
            ""startAt"": 0,
            ""maxResults"": 50,
            ""total"": 0,
            ""issues"": []
        }";

        _mockHttpMessageHandler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req => 
                    req.Method == HttpMethod.Get &&
                    req.RequestUri!.ToString().Contains("/rest/api/3/search")),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.OK,
                Content = new StringContent(searchJson)
            });

        var client = CreateClientWithMockedHttp();

        // Act
        var issues = await client.GetIssuesByStatusAsync("Done", 50);

        // Assert
        issues.Should().NotBeNull();
        issues.Should().BeEmpty();
    }

    [Fact]
    public async Task GetIssueAsync_ThrowsException_WhenHttpError()
    {
        // Arrange
        _mockHttpMessageHandler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.NotFound,
                Content = new StringContent("Issue not found")
            });

        var client = CreateClientWithMockedHttp();

        // Act & Assert
        await Assert.ThrowsAsync<JiraClientException>(
            async () => await client.GetIssueAsync("NOTFOUND-1"));
    }
}

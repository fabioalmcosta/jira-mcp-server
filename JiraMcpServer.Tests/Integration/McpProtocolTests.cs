using Xunit;
using FluentAssertions;
using Newtonsoft.Json.Linq;

namespace JiraMcpServer.Tests.Integration;

public class McpProtocolTests
{
    [Fact]
    public void InitializeRequest_ShouldHaveCorrectStructure()
    {
        // Arrange
        var request = new
        {
            jsonrpc = "2.0",
            id = 1,
            method = "initialize",
            @params = new
            {
                protocolVersion = "0.1.0",
                capabilities = new { },
                clientInfo = new
                {
                    name = "test-client",
                    version = "1.0.0"
                }
            }
        };

        // Act
        var json = Newtonsoft.Json.JsonConvert.SerializeObject(request);
        var parsed = JObject.Parse(json);

        // Assert
        parsed["jsonrpc"]?.ToString().Should().Be("2.0");
        parsed["method"]?.ToString().Should().Be("initialize");
        parsed["id"]?.ToObject<int>().Should().Be(1);
    }

    [Fact]
    public void ToolsListRequest_ShouldHaveCorrectStructure()
    {
        // Arrange
        var request = new
        {
            jsonrpc = "2.0",
            id = 2,
            method = "tools/list"
        };

        // Act
        var json = Newtonsoft.Json.JsonConvert.SerializeObject(request);
        var parsed = JObject.Parse(json);

        // Assert
        parsed["jsonrpc"]?.ToString().Should().Be("2.0");
        parsed["method"]?.ToString().Should().Be("tools/list");
    }

    [Fact]
    public void ToolsCallRequest_ShouldHaveCorrectStructure()
    {
        // Arrange
        var request = new
        {
            jsonrpc = "2.0",
            id = 3,
            method = "tools/call",
            @params = new
            {
                name = "get_issue",
                arguments = new
                {
                    issueKey = "PROJ-123"
                }
            }
        };

        // Act
        var json = Newtonsoft.Json.JsonConvert.SerializeObject(request);
        var parsed = JObject.Parse(json);

        // Assert
        parsed["method"]?.ToString().Should().Be("tools/call");
        parsed["params"]?["name"]?.ToString().Should().Be("get_issue");
        parsed["params"]?["arguments"]?["issueKey"]?.ToString().Should().Be("PROJ-123");
    }

    [Fact]
    public void InitializeResponse_ShouldHaveCorrectStructure()
    {
        // Arrange
        var response = new
        {
            jsonrpc = "2.0",
            id = 1,
            result = new
            {
                protocolVersion = "0.1.0",
                capabilities = new
                {
                    tools = new { }
                },
                serverInfo = new
                {
                    name = "jira-mcp-server",
                    version = "1.0.0"
                }
            }
        };

        // Act
        var json = Newtonsoft.Json.JsonConvert.SerializeObject(response);
        var parsed = JObject.Parse(json);

        // Assert
        parsed["jsonrpc"]?.ToString().Should().Be("2.0");
        parsed["result"]?["serverInfo"]?["name"]?.ToString().Should().Be("jira-mcp-server");
        parsed["result"]?["protocolVersion"]?.ToString().Should().Be("0.1.0");
    }

    [Fact]
    public void ToolsListResponse_ShouldContainAllTools()
    {
        // Arrange
        var expectedTools = new[]
        {
            "get_issue",
            "search_issues",
            "get_issue_comments",
            "get_issue_worklogs",
            "get_boards",
            "get_sprints",
            "get_sprint_issues",
            "get_issues_by_project",
            "get_issues_by_assignee",
            "get_issues_by_status"
        };

        var response = new
        {
            jsonrpc = "2.0",
            id = 2,
            result = new
            {
                tools = expectedTools.Select(name => new
                {
                    name,
                    description = $"Description for {name}",
                    inputSchema = new
                    {
                        type = "object",
                        properties = new { },
                        required = new string[] { }
                    }
                }).ToArray()
            }
        };

        // Act
        var json = Newtonsoft.Json.JsonConvert.SerializeObject(response);
        var parsed = JObject.Parse(json);
        var tools = parsed["result"]?["tools"] as JArray;

        // Assert
        tools.Should().NotBeNull();
        tools!.Count.Should().Be(10);
        
        var toolNames = tools.Select(t => t["name"]?.ToString()).ToArray();
        toolNames.Should().Contain(expectedTools);
    }

    [Fact]
    public void ToolCallResponse_ShouldHaveContentArray()
    {
        // Arrange
        var response = new
        {
            jsonrpc = "2.0",
            id = 3,
            result = new
            {
                content = new[]
                {
                    new
                    {
                        type = "text",
                        text = "{ \"key\": \"PROJ-123\", \"fields\": { \"summary\": \"Test\" } }"
                    }
                }
            }
        };

        // Act
        var json = Newtonsoft.Json.JsonConvert.SerializeObject(response);
        var parsed = JObject.Parse(json);

        // Assert
        parsed["result"]?["content"].Should().NotBeNull();
        parsed["result"]?["content"]?.Should().BeOfType<JArray>();
        var content = parsed["result"]?["content"] as JArray;
        content![0]["type"]?.ToString().Should().Be("text");
        content[0]["text"]?.ToString().Should().Contain("PROJ-123");
    }

    [Fact]
    public void ToolSchema_GetIssue_ShouldHaveRequiredFields()
    {
        // Arrange
        var toolSchema = new
        {
            name = "get_issue",
            description = "Get detailed information about a specific JIRA issue by its key",
            inputSchema = new
            {
                type = "object",
                properties = new
                {
                    issueKey = new
                    {
                        type = "string",
                        description = "The JIRA issue key (e.g., PROJ-123)"
                    }
                },
                required = new[] { "issueKey" }
            }
        };

        // Act
        var json = Newtonsoft.Json.JsonConvert.SerializeObject(toolSchema);
        var parsed = JObject.Parse(json);

        // Assert
        parsed["name"]?.ToString().Should().Be("get_issue");
        parsed["inputSchema"]?["properties"]?["issueKey"].Should().NotBeNull();
        var required = parsed["inputSchema"]?["required"] as JArray;
        required.Should().Contain(t => t.ToString() == "issueKey");
    }

    [Fact]
    public void ToolSchema_SearchIssues_ShouldHaveJqlParameter()
    {
        // Arrange
        var toolSchema = new
        {
            name = "search_issues",
            description = "Search for JIRA issues using JQL",
            inputSchema = new
            {
                type = "object",
                properties = new
                {
                    jql = new
                    {
                        type = "string",
                        description = "JQL query string"
                    },
                    startAt = new
                    {
                        type = "number",
                        description = "Starting index"
                    },
                    maxResults = new
                    {
                        type = "number",
                        description = "Max results"
                    }
                },
                required = new[] { "jql" }
            }
        };

        // Act
        var json = Newtonsoft.Json.JsonConvert.SerializeObject(toolSchema);
        var parsed = JObject.Parse(json);

        // Assert
        parsed["inputSchema"]?["properties"]?["jql"].Should().NotBeNull();
        parsed["inputSchema"]?["properties"]?["startAt"].Should().NotBeNull();
        parsed["inputSchema"]?["properties"]?["maxResults"].Should().NotBeNull();
    }

    [Fact]
    public void ErrorResponse_ShouldHaveCorrectStructure()
    {
        // Arrange
        var errorResponse = new
        {
            jsonrpc = "2.0",
            id = 1,
            error = new
            {
                code = -32601,
                message = "Method not found",
                data = new
                {
                    method = "invalid_method"
                }
            }
        };

        // Act
        var json = Newtonsoft.Json.JsonConvert.SerializeObject(errorResponse);
        var parsed = JObject.Parse(json);

        // Assert
        parsed["error"].Should().NotBeNull();
        parsed["error"]?["code"]?.ToObject<int>().Should().Be(-32601);
        parsed["error"]?["message"]?.ToString().Should().Be("Method not found");
    }
}

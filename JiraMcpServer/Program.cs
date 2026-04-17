using JiraMcpServer.Models;
using JiraMcpServer.Services;
using JiraMcpServer.Tools;
using Microsoft.AspNetCore.Mvc;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// Load JIRA configuration from appsettings.json (standard .NET configuration)
var jiraConfig = builder.Configuration.GetSection("Jira").Get<JiraConfig>() ?? new JiraConfig();

// Environment variables override appsettings (for Docker/production)
var envBaseUrl = Environment.GetEnvironmentVariable("JIRA_BASE_URL");
var envEmail = Environment.GetEnvironmentVariable("JIRA_EMAIL");
var envApiToken = Environment.GetEnvironmentVariable("JIRA_API_TOKEN");

if (!string.IsNullOrEmpty(envBaseUrl)) jiraConfig.BaseUrl = envBaseUrl;
if (!string.IsNullOrEmpty(envEmail)) jiraConfig.Email = envEmail;
if (!string.IsNullOrEmpty(envApiToken)) jiraConfig.ApiToken = envApiToken;

// Validate configuration
var jiraConfigured = !string.IsNullOrEmpty(jiraConfig.BaseUrl) && 
                     !string.IsNullOrEmpty(jiraConfig.Email) && 
                     !string.IsNullOrEmpty(jiraConfig.ApiToken);

if (!jiraConfigured)
{
    Console.Error.WriteLine("❌ Warning: JIRA credentials not fully configured.");
    Console.Error.WriteLine("   Configure in appsettings.json or set environment variables:");
    Console.Error.WriteLine("   - Jira:BaseUrl / JIRA_BASE_URL");
    Console.Error.WriteLine("   - Jira:Email / JIRA_EMAIL");
    Console.Error.WriteLine("   - Jira:ApiToken / JIRA_API_TOKEN");
}
else
{
    Console.WriteLine($"✅ JIRA configured for: {jiraConfig.BaseUrl}");
}

// Register JIRA services
builder.Services.AddSingleton(jiraConfig);
builder.Services.AddSingleton<JiraClient>();

// Add Swagger for API testing
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "JIRA MCP Server API",
        Version = "v1",
        Description = "REST API for JIRA MCP Server - Access JIRA issues, comments, worklogs, sprints, and boards"
    });
});

// Configure MCP Server with HTTP transport (stateless to avoid session-not-found errors)
builder.Services
    .AddMcpServer()
    .WithHttpTransport(options =>
    {
        options.Stateless = true;
    })
    .WithTools<JiraTools>();

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

var app = builder.Build();

// Enable Swagger UI
app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "JIRA MCP Server API v1");
    c.RoutePrefix = string.Empty; // Swagger at root
});

app.UseCors();

// Map MCP endpoints (handles /sse and /message automatically)
app.MapMcp();

// Health check endpoint
app.MapGet("/health", () => Results.Ok(new
{
    status = "healthy",
    timestamp = DateTime.UtcNow,
    jiraConfigured
})).WithTags("Health");

// ============================================================
// JIRA REST API Endpoints (for debugging/testing)
// ============================================================
var jiraGroup = app.MapGroup("/api/jira").WithTags("JIRA");

jiraGroup.MapGet("/issues/{issueKey}", async (string issueKey, [FromServices] JiraClient client) =>
{
    try
    {
        var issue = await client.GetIssueAsync(issueKey);
        return issue is null ? Results.NotFound() : Results.Ok(issue);
    }
    catch (JiraClientException ex)
    {
        return Results.Problem(ex.Message, statusCode: ex.StatusCode);
    }
}).WithName("GetIssue");

jiraGroup.MapGet("/search", async ([FromQuery] string jql, [FromQuery] int maxResults, [FromServices] JiraClient client) =>
{
    try
    {
        maxResults = maxResults > 0 ? maxResults : 50;
        var results = await client.SearchIssuesAsync(jql, maxResults: maxResults);
        return Results.Ok(results);
    }
    catch (JiraClientException ex)
    {
        return Results.Problem(ex.Message, statusCode: ex.StatusCode);
    }
}).WithName("SearchIssues");

jiraGroup.MapGet("/issues/{issueKey}/comments", async (string issueKey, [FromServices] JiraClient client) =>
{
    try
    {
        var comments = await client.GetIssueCommentsAsync(issueKey);
        return Results.Ok(comments);
    }
    catch (JiraClientException ex)
    {
        return Results.Problem(ex.Message, statusCode: ex.StatusCode);
    }
}).WithName("GetIssueComments");

jiraGroup.MapGet("/issues/{issueKey}/worklogs", async (string issueKey, [FromServices] JiraClient client) =>
{
    try
    {
        var worklogs = await client.GetIssueWorklogsAsync(issueKey);
        return Results.Ok(worklogs);
    }
    catch (JiraClientException ex)
    {
        return Results.Problem(ex.Message, statusCode: ex.StatusCode);
    }
}).WithName("GetIssueWorklogs");

jiraGroup.MapGet("/boards", async ([FromServices] JiraClient client) =>
{
    try
    {
        var boards = await client.GetBoardsAsync();
        return Results.Ok(boards);
    }
    catch (JiraClientException ex)
    {
        return Results.Problem(ex.Message, statusCode: ex.StatusCode);
    }
}).WithName("GetBoards");

jiraGroup.MapGet("/boards/{boardId}/sprints", async (int boardId, [FromServices] JiraClient client) =>
{
    try
    {
        var sprints = await client.GetSprintsAsync(boardId);
        return Results.Ok(sprints);
    }
    catch (JiraClientException ex)
    {
        return Results.Problem(ex.Message, statusCode: ex.StatusCode);
    }
}).WithName("GetSprints");

jiraGroup.MapGet("/sprints/{sprintId}/issues", async (int sprintId, [FromServices] JiraClient client) =>
{
    try
    {
        var issues = await client.GetSprintIssuesAsync(sprintId);
        return Results.Ok(issues);
    }
    catch (JiraClientException ex)
    {
        return Results.Problem(ex.Message, statusCode: ex.StatusCode);
    }
}).WithName("GetSprintIssues");

jiraGroup.MapGet("/projects/{projectKey}/issues", async (string projectKey, [FromServices] JiraClient client) =>
{
    try
    {
        var issues = await client.GetIssuesByProjectAsync(projectKey);
        return Results.Ok(issues);
    }
    catch (JiraClientException ex)
    {
        return Results.Problem(ex.Message, statusCode: ex.StatusCode);
    }
}).WithName("GetIssuesByProject");

jiraGroup.MapGet("/assignees/{assignee}/issues", async (string assignee, [FromServices] JiraClient client) =>
{
    try
    {
        var issues = await client.GetIssuesByAssigneeAsync(assignee);
        return Results.Ok(issues);
    }
    catch (JiraClientException ex)
    {
        return Results.Problem(ex.Message, statusCode: ex.StatusCode);
    }
}).WithName("GetIssuesByAssignee");

jiraGroup.MapGet("/statuses/{status}/issues", async (string status, [FromServices] JiraClient client) =>
{
    try
    {
        var issues = await client.GetIssuesByStatusAsync(status);
        return Results.Ok(issues);
    }
    catch (JiraClientException ex)
    {
        return Results.Problem(ex.Message, statusCode: ex.StatusCode);
    }
}).WithName("GetIssuesByStatus");

jiraGroup.MapGet("/users/search", async ([FromQuery] string query, [FromQuery] int maxResults, [FromServices] JiraClient client) =>
{
    try
    {
        maxResults = maxResults > 0 ? maxResults : 50;
        var users = await client.SearchUsersAsync(query, maxResults);
        return Results.Ok(users);
    }
    catch (JiraClientException ex)
    {
        return Results.Problem(ex.Message, statusCode: ex.StatusCode);
    }
}).WithName("SearchUsers");

jiraGroup.MapGet("/users/{accountId}", async (string accountId, [FromServices] JiraClient client) =>
{
    try
    {
        var user = await client.GetUserAsync(accountId);
        return user is null ? Results.NotFound() : Results.Ok(user);
    }
    catch (JiraClientException ex)
    {
        return Results.Problem(ex.Message, statusCode: ex.StatusCode);
    }
}).WithName("GetUser");

jiraGroup.MapGet("/projects/{projectKey}/assignable-users", async (string projectKey, [FromQuery] int maxResults, [FromServices] JiraClient client) =>
{
    try
    {
        maxResults = maxResults > 0 ? maxResults : 50;
        var users = await client.GetAssignableUsersAsync(projectKey, maxResults);
        return Results.Ok(users);
    }
    catch (JiraClientException ex)
    {
        return Results.Problem(ex.Message, statusCode: ex.StatusCode);
    }
}).WithName("GetAssignableUsers");

Console.WriteLine("🚀 JIRA MCP Server starting...");
Console.WriteLine("📖 Swagger UI: http://localhost:5006");
Console.WriteLine("🔌 MCP SSE: http://localhost:5006/sse");
Console.WriteLine("💚 Health: http://localhost:5006/health");

app.Run();

using System.ComponentModel;
using ModelContextProtocol.Server;
using JiraMcpServer.Services;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;

namespace JiraMcpServer.Tools;

[McpServerToolType]
public class JiraTools
{
    private readonly JiraClient _jiraClient;
    private readonly ILogger<JiraTools> _logger;

    public JiraTools(JiraClient jiraClient, ILogger<JiraTools> logger)
    {
        _jiraClient = jiraClient;
        _logger = logger;
    }

    [McpServerTool(Name = "jira_get_issue"), Description("Retrieves complete details of a single JIRA issue by its key. Returns: issue summary, description, status, priority, assignee, reporter, created/updated dates, comments count, and all custom fields. USE THIS WHEN: User asks for details about a specific issue (e.g., 'show me PROJ-123', 'what is the status of MYAPP-456'). DO NOT USE for searching multiple issues.")]
    public async Task<string> GetIssue(
        [Description("JIRA issue key in format: PROJECT-NUMBER (e.g., PROJ-123, MYPROJECT-456). Must be exact issue key, not a search term.")] string issueKey)
    {
        try
        {
            var issue = await _jiraClient.GetIssueAsync(issueKey);
            return JsonConvert.SerializeObject(issue, Formatting.Indented);
        }
        catch (JiraClientException ex)
        {
            _logger.LogError(ex, "JIRA API error retrieving issue {IssueKey} (HTTP {StatusCode})", issueKey, ex.StatusCode);
            return JsonConvert.SerializeObject(new { error = ex.Message, statusCode = ex.StatusCode }, Formatting.Indented);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error retrieving issue {IssueKey}", issueKey);
            return JsonConvert.SerializeObject(new { error = $"Unexpected error retrieving issue {issueKey}: {ex.Message}" }, Formatting.Indented);
        }
    }

    [McpServerTool(Name = "jira_search_issues"), Description("Searches for multiple JIRA issues using JQL (JIRA Query Language) and returns a list of matching issues. Returns: array of issues with key, summary, status, assignee, priority. USE THIS WHEN: Need to find issues based on complex criteria, multiple conditions, or custom queries. EXAMPLES: 'project = MYPROJ AND status = \"In Progress\"', 'assignee = john.doe AND priority = High', 'created >= -7d'. DO NOT USE for simple queries covered by other specialized tools (use jira_get_issues_by_project, jira_get_issues_by_assignee, or jira_get_issues_by_status instead for simpler queries).")]
    public async Task<string> SearchJiraIssues(
        [Description("JQL (JIRA Query Language) query string. Examples: 'project = MYPROJ', 'assignee = currentUser() AND status != Done', 'created >= startOfWeek()'. See JIRA JQL documentation for syntax.")] string jql,
        [Description("Maximum number of results to return. Default: 50. Set higher for large result sets.")] int maxResults = 50)
    {
        try
        {
            var results = await _jiraClient.SearchIssuesAsync(jql, maxResults: maxResults);
            return JsonConvert.SerializeObject(results, Formatting.Indented);
        }
        catch (JiraClientException ex)
        {
            _logger.LogError(ex, "JIRA API error searching issues with JQL '{Jql}' (HTTP {StatusCode})", jql, ex.StatusCode);
            return JsonConvert.SerializeObject(new { error = ex.Message, statusCode = ex.StatusCode }, Formatting.Indented);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error searching issues with JQL '{Jql}'", jql);
            return JsonConvert.SerializeObject(new { error = $"Unexpected error searching issues: {ex.Message}" }, Formatting.Indented);
        }
    }

    [McpServerTool(Name = "jira_get_issue_comments"), Description("Retrieves all comments/discussion from a specific JIRA issue. Returns: array of comments with author, body text, and timestamp. USE THIS WHEN: User asks to see comments, discussion, or conversation history on an issue (e.g., 'show comments on PROJ-123', 'what did people say about this issue'). Each comment includes who wrote it and when.")]
    public async Task<string> GetJiraIssueComments(
        [Description("JIRA issue key (e.g., PROJ-123). Must be a valid existing issue key.")] string issueKey)
    {
        try
        {
            var comments = await _jiraClient.GetIssueCommentsAsync(issueKey);
            return JsonConvert.SerializeObject(comments, Formatting.Indented);
        }
        catch (JiraClientException ex)
        {
            _logger.LogError(ex, "JIRA API error retrieving comments for {IssueKey} (HTTP {StatusCode})", issueKey, ex.StatusCode);
            return JsonConvert.SerializeObject(new { error = ex.Message, statusCode = ex.StatusCode }, Formatting.Indented);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error retrieving comments for {IssueKey}", issueKey);
            return JsonConvert.SerializeObject(new { error = $"Unexpected error retrieving comments for {issueKey}: {ex.Message}" }, Formatting.Indented);
        }
    }

    [McpServerTool(Name = "jira_get_issue_worklogs"), Description("Retrieves time tracking entries (worklogs) for a specific JIRA issue. Returns: array of work log entries with author, time spent, date started, and description. USE THIS WHEN: User asks about time logged, hours spent, or work tracking (e.g., 'how much time was logged on PROJ-123', 'show me time entries for this issue'). Useful for time reporting and burndown calculations.")]
    public async Task<string> GetJiraIssueWorklogs(
        [Description("JIRA issue key (e.g., PROJ-123). Must be a valid existing issue key.")] string issueKey)
    {
        try
        {
            var worklogs = await _jiraClient.GetIssueWorklogsAsync(issueKey);
            return JsonConvert.SerializeObject(worklogs, Formatting.Indented);
        }
        catch (JiraClientException ex)
        {
            _logger.LogError(ex, "JIRA API error retrieving worklogs for {IssueKey} (HTTP {StatusCode})", issueKey, ex.StatusCode);
            return JsonConvert.SerializeObject(new { error = ex.Message, statusCode = ex.StatusCode }, Formatting.Indented);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error retrieving worklogs for {IssueKey}", issueKey);
            return JsonConvert.SerializeObject(new { error = $"Unexpected error retrieving worklogs for {issueKey}: {ex.Message}" }, Formatting.Indented);
        }
    }

    [McpServerTool(Name = "jira_get_boards"), Description("Lists all agile boards (Scrum and Kanban) in JIRA. Returns: array of boards with ID, name, and type. USE THIS WHEN: User asks to see all boards, find a board ID, or list available boards (e.g., 'show me all boards', 'what boards exist', 'list agile boards'). Use the returned board ID with jira_get_sprints to get sprints for a specific board.")]
    public async Task<string> GetJiraBoards()
    {
        try
        {
            var boards = await _jiraClient.GetBoardsAsync();
            return JsonConvert.SerializeObject(boards, Formatting.Indented);
        }
        catch (JiraClientException ex)
        {
            _logger.LogError(ex, "JIRA API error retrieving boards (HTTP {StatusCode})", ex.StatusCode);
            return JsonConvert.SerializeObject(new { error = ex.Message, statusCode = ex.StatusCode }, Formatting.Indented);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error retrieving boards");
            return JsonConvert.SerializeObject(new { error = $"Unexpected error retrieving boards: {ex.Message}" }, Formatting.Indented);
        }
    }

    [McpServerTool(Name = "jira_get_sprints"), Description("Lists all sprints for a specific JIRA Scrum board, including active, future, and closed sprints. Returns: array of sprints with ID, name, state (active/future/closed), start/end dates. USE THIS WHEN: User asks about sprints on a board (e.g., 'show me sprints', 'what sprints are in board X', 'current sprint'). You need a board ID first (use jira_get_boards). Use the returned sprint ID with jira_get_sprint_issues to see issues in a sprint.")]
    public async Task<string> GetJiraSprints(
        [Description("JIRA board ID (numeric). Get this from jira_get_boards first. Example: 123")] int boardId)
    {
        try
        {
            var sprints = await _jiraClient.GetSprintsAsync(boardId);
            return JsonConvert.SerializeObject(sprints, Formatting.Indented);
        }
        catch (JiraClientException ex)
        {
            _logger.LogError(ex, "JIRA API error retrieving sprints for board {BoardId} (HTTP {StatusCode})", boardId, ex.StatusCode);
            return JsonConvert.SerializeObject(new { error = ex.Message, statusCode = ex.StatusCode }, Formatting.Indented);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error retrieving sprints for board {BoardId}", boardId);
            return JsonConvert.SerializeObject(new { error = $"Unexpected error retrieving sprints for board {boardId}: {ex.Message}" }, Formatting.Indented);
        }
    }

    [McpServerTool(Name = "jira_get_sprint_issues"), Description("Lists all JIRA issues assigned to a specific sprint. Returns: array of issues in the sprint with key, summary, status, assignee, story points. USE THIS WHEN: User asks about sprint contents, sprint backlog, or issues in a sprint (e.g., 'show issues in sprint 5', 'what is in the current sprint', 'sprint backlog'). You need a sprint ID first (use jira_get_sprints). Useful for sprint planning and tracking.")]
    public async Task<string> GetJiraSprintIssues(
        [Description("JIRA sprint ID (numeric). Get this from jira_get_sprints first. Example: 456")] int sprintId)
    {
        try
        {
            var issues = await _jiraClient.GetSprintIssuesAsync(sprintId);
            return JsonConvert.SerializeObject(issues, Formatting.Indented);
        }
        catch (JiraClientException ex)
        {
            _logger.LogError(ex, "JIRA API error retrieving issues for sprint {SprintId} (HTTP {StatusCode})", sprintId, ex.StatusCode);
            return JsonConvert.SerializeObject(new { error = ex.Message, statusCode = ex.StatusCode }, Formatting.Indented);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error retrieving issues for sprint {SprintId}", sprintId);
            return JsonConvert.SerializeObject(new { error = $"Unexpected error retrieving sprint {sprintId} issues: {ex.Message}" }, Formatting.Indented);
        }
    }

    [McpServerTool(Name = "jira_get_issues_by_project"), Description("Lists all JIRA issues in a specific project. Returns: array of all issues in the project with key, summary, status, assignee, priority. USE THIS WHEN: User asks for all issues in a project (e.g., 'show me all PROJ issues', 'list everything in project MYAPP'). This is a simple project-wide query. For filtered results within a project, use jira_search_issues with JQL instead.")]
    public async Task<string> GetJiraIssuesByProject(
        [Description("JIRA project key (e.g., PROJ, MYPROJECT). This is the project abbreviation, usually 2-10 uppercase letters seen at the start of issue keys.")] string projectKey)
    {
        try
        {
            var issues = await _jiraClient.GetIssuesByProjectAsync(projectKey);
            return JsonConvert.SerializeObject(issues, Formatting.Indented);
        }
        catch (JiraClientException ex)
        {
            _logger.LogError(ex, "JIRA API error retrieving issues for project {ProjectKey} (HTTP {StatusCode})", projectKey, ex.StatusCode);
            return JsonConvert.SerializeObject(new { error = ex.Message, statusCode = ex.StatusCode }, Formatting.Indented);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error retrieving issues for project {ProjectKey}", projectKey);
            return JsonConvert.SerializeObject(new { error = $"Unexpected error retrieving issues for project {projectKey}: {ex.Message}" }, Formatting.Indented);
        }
    }

    [McpServerTool(Name = "jira_get_issues_by_assignee"), Description("Lists all JIRA issues assigned to a specific person. Returns: array of issues assigned to that person with key, summary, status, priority. USE THIS WHEN: User asks for someone's issues or workload (e.g., 'show me Fabio's issues', 'what is John working on', 'my assigned issues', 'issues for john.doe@company.com'). Accepts person's name, email, username, or JIRA account ID. This is the BEST TOOL for person-based issue queries.")]
    public async Task<string> GetJiraIssuesByAssignee(
        [Description("Person's name (e.g., 'Fabio Costa'), username (e.g., 'john.doe'), email (e.g., 'john.doe@company.com'), or JIRA account ID. The system will search for matching users.")] string assignee)
    {
        try
        {
            var issues = await _jiraClient.GetIssuesByAssigneeAsync(assignee);
            return JsonConvert.SerializeObject(issues, Formatting.Indented);
        }
        catch (JiraClientException ex)
        {
            _logger.LogError(ex, "JIRA API error retrieving issues for assignee {Assignee} (HTTP {StatusCode})", assignee, ex.StatusCode);
            return JsonConvert.SerializeObject(new { error = ex.Message, statusCode = ex.StatusCode }, Formatting.Indented);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error retrieving issues for assignee {Assignee}", assignee);
            return JsonConvert.SerializeObject(new { error = $"Unexpected error retrieving issues for assignee {assignee}: {ex.Message}" }, Formatting.Indented);
        }
    }

    [McpServerTool(Name = "jira_get_issues_by_status"), Description("Lists all JIRA issues with a specific status across all projects. Returns: array of issues with that status showing key, summary, project, assignee. USE THIS WHEN: User asks for issues by workflow state (e.g., 'show me all In Progress issues', 'what is Done', 'list To Do items'). Common statuses: 'To Do', 'In Progress', 'Done', 'Open', 'Closed', 'Blocked'. Status names are case-sensitive and must match JIRA workflow.")]
    public async Task<string> GetJiraIssuesByStatus(
        [Description("JIRA status name exactly as it appears in JIRA workflow (e.g., 'In Progress', 'Done', 'To Do', 'Open', 'Blocked'). Status names are case-sensitive.")] string status)
    {
        try
        {
            var issues = await _jiraClient.GetIssuesByStatusAsync(status);
            return JsonConvert.SerializeObject(issues, Formatting.Indented);
        }
        catch (JiraClientException ex)
        {
            _logger.LogError(ex, "JIRA API error retrieving issues with status {Status} (HTTP {StatusCode})", status, ex.StatusCode);
            return JsonConvert.SerializeObject(new { error = ex.Message, statusCode = ex.StatusCode }, Formatting.Indented);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error retrieving issues with status {Status}", status);
            return JsonConvert.SerializeObject(new { error = $"Unexpected error retrieving issues with status {status}: {ex.Message}" }, Formatting.Indented);
        }
    }

    [McpServerTool(Name = "jira_search_users"), Description("Searches for JIRA users by name or email address. Returns: array of users with account ID, display name, email address, and active status. USE THIS WHEN: User asks to find people in JIRA (e.g., 'search for John', 'find user by email john@company.com', 'who is the user named Fabio'). Use this to get account IDs needed for jira_get_user or to find assignable users. Returns partial matches.")]
    public async Task<string> SearchJiraUsers(
        [Description("Search query - person's name or email address. Supports partial matches (e.g., 'Fabio', 'Costa', 'john@company.com', 'john.doe')")] string query,
        [Description("Maximum number of results to return. Default: 50. Use smaller numbers for faster response.")] int maxResults = 50)
    {
        try
        {
            var users = await _jiraClient.SearchUsersAsync(query, maxResults);
            return JsonConvert.SerializeObject(users, Formatting.Indented);
        }
        catch (JiraClientException ex)
        {
            _logger.LogError(ex, "JIRA API error searching users with query '{Query}' (HTTP {StatusCode})", query, ex.StatusCode);
            return JsonConvert.SerializeObject(new { error = ex.Message, statusCode = ex.StatusCode }, Formatting.Indented);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error searching users with query '{Query}'", query);
            return JsonConvert.SerializeObject(new { error = $"Unexpected error searching users: {ex.Message}" }, Formatting.Indented);
        }
    }

    [McpServerTool(Name = "jira_get_user"), Description("Retrieves detailed information about a specific JIRA user by their account ID. Returns: user's account ID, display name, email, avatar URLs, account type, and active status. USE THIS WHEN: You have a user's account ID and need their full details. Account IDs look like '5b10ac8d82e05b22cc7d4ef5'. Use jira_search_users first if you only have a name or email.")]
    public async Task<string> GetJiraUser(
        [Description("JIRA user account ID (e.g., '5b10ac8d82e05b22cc7d4ef5'). This is a long alphanumeric string. Get this from jira_search_users or from issue assignee/reporter fields.")] string accountId)
    {
        try
        {
            var user = await _jiraClient.GetUserAsync(accountId);
            return JsonConvert.SerializeObject(user, Formatting.Indented);
        }
        catch (JiraClientException ex)
        {
            _logger.LogError(ex, "JIRA API error retrieving user {AccountId} (HTTP {StatusCode})", accountId, ex.StatusCode);
            return JsonConvert.SerializeObject(new { error = ex.Message, statusCode = ex.StatusCode }, Formatting.Indented);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error retrieving user {AccountId}", accountId);
            return JsonConvert.SerializeObject(new { error = $"Unexpected error retrieving user {accountId}: {ex.Message}" }, Formatting.Indented);
        }
    }

    [McpServerTool(Name = "jira_get_assignable_users"), Description("Lists users who can be assigned to issues in a specific project (team members with appropriate permissions). Returns: array of users with account ID, display name, email who have permission to be assigned work in this project. USE THIS WHEN: User asks who can work on issues in a project (e.g., 'who can I assign issues to in project PROJ', 'show me team members for MYAPP', 'list developers in project'). Useful for assignment and team planning.")]
    public async Task<string> GetJiraAssignableUsers(
        [Description("JIRA project key (e.g., PROJ, MYPROJECT). Users returned will have permission to be assigned issues in this project.")] string projectKey,
        [Description("Maximum number of results to return. Default: 50. Most projects have fewer than 50 assignable users.")] int maxResults = 50)
    {
        try
        {
            var users = await _jiraClient.GetAssignableUsersAsync(projectKey, maxResults);
            return JsonConvert.SerializeObject(users, Formatting.Indented);
        }
        catch (JiraClientException ex)
        {
            _logger.LogError(ex, "JIRA API error retrieving assignable users for project {ProjectKey} (HTTP {StatusCode})", projectKey, ex.StatusCode);
            return JsonConvert.SerializeObject(new { error = ex.Message, statusCode = ex.StatusCode }, Formatting.Indented);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error retrieving assignable users for project {ProjectKey}", projectKey);
            return JsonConvert.SerializeObject(new { error = $"Unexpected error retrieving assignable users for project {projectKey}: {ex.Message}" }, Formatting.Indented);
        }
    }
}


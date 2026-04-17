using System.Net.Http.Headers;
using System.Text;
using Newtonsoft.Json;
using JiraMcpServer.Models;

namespace JiraMcpServer.Services;

public class JiraClientException : Exception
{
    public int StatusCode { get; }
    public string? ResponseBody { get; }

    public JiraClientException(string message, int statusCode, string? responseBody = null) 
        : base(message)
    {
        StatusCode = statusCode;
        ResponseBody = responseBody;
    }
}

public class JiraClient
{
    private readonly HttpClient _httpClient;
    private readonly JiraConfig _config;
    private readonly string _baseUrl;

    public JiraClient(JiraConfig config)
    {
        _config = config;
        
        if (string.IsNullOrEmpty(config.BaseUrl))
        {
            _httpClient = new HttpClient();
            _baseUrl = string.Empty;
            return;
        }
        
        _baseUrl = config.BaseUrl.TrimEnd('/');
        
        _httpClient = new HttpClient
        {
            BaseAddress = new Uri(_baseUrl + "/rest/api/3/")
        };
        
        var authToken = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{_config.Email}:{_config.ApiToken}"));
        _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", authToken);
        _httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
    }

    private async Task<string> SendRequestAsync(string relativeUrl)
    {
        if (string.IsNullOrEmpty(_config.BaseUrl))
        {
            throw new JiraClientException("JIRA is not configured. Set JIRA_BASE_URL, JIRA_EMAIL, and JIRA_API_TOKEN environment variables.", 503);
        }

        var response = await _httpClient.GetAsync(relativeUrl);
        var content = await response.Content.ReadAsStringAsync();
        
        if (!response.IsSuccessStatusCode)
        {
            var errorMessage = $"JIRA API error: {response.StatusCode}";
            
            // Try to parse JIRA error message
            try
            {
                dynamic? errorObj = JsonConvert.DeserializeObject<dynamic>(content);
                if (errorObj?.errorMessages != null && errorObj.errorMessages.Count > 0)
                {
                    errorMessage = $"JIRA error: {errorObj.errorMessages[0]}";
                }
                else if (errorObj?.errors != null)
                {
                    var errors = new List<string>();
                    foreach (var prop in errorObj.errors)
                    {
                        errors.Add($"{prop.Name}: {prop.Value}");
                    }
                    if (errors.Count > 0)
                    {
                        errorMessage = $"JIRA error: {string.Join(", ", errors)}";
                    }
                }
            }
            catch { }
            
            throw new JiraClientException(errorMessage, (int)response.StatusCode, content);
        }
        
        return content;
    }

    private async Task<string> SendAgileRequestAsync(string relativeUrl)
    {
        if (string.IsNullOrEmpty(_config.BaseUrl))
        {
            throw new JiraClientException("JIRA is not configured. Set JIRA_BASE_URL, JIRA_EMAIL, and JIRA_API_TOKEN environment variables.", 503);
        }

        // Agile API has a different base path
        var fullUrl = $"{_baseUrl}/rest/agile/1.0/{relativeUrl}";
        var response = await _httpClient.GetAsync(fullUrl);
        var content = await response.Content.ReadAsStringAsync();
        
        if (!response.IsSuccessStatusCode)
        {
            var errorMessage = $"JIRA API error: {response.StatusCode}";
            try
            {
                dynamic? errorObj = JsonConvert.DeserializeObject<dynamic>(content);
                if (errorObj?.errorMessages != null && errorObj.errorMessages.Count > 0)
                {
                    errorMessage = $"JIRA error: {errorObj.errorMessages[0]}";
                }
            }
            catch { }
            
            throw new JiraClientException(errorMessage, (int)response.StatusCode, content);
        }
        
        return content;
    }

    public async Task<JiraIssue?> GetIssueAsync(string issueKey)
    {
        var content = await SendRequestAsync($"issue/{issueKey}?expand=names");
        return JsonConvert.DeserializeObject<JiraIssue>(content);
    }

    public async Task<JiraSearchResults> SearchIssuesAsync(string jql, int startAt = 0, int maxResults = 50)
    {
        // Use the new /rest/api/3/search/jql GET endpoint
        // See: https://developer.atlassian.com/changelog/#CHANGE-2046
        var encodedJql = Uri.EscapeDataString(jql);
        var fields = "key,summary,status,assignee,reporter,priority,created,updated,issuetype,project,description,timetracking,parent,labels";
        var url = $"search/jql?jql={encodedJql}&maxResults={maxResults}&fields={fields}";
        
        var content = await SendRequestAsync(url);
        return JsonConvert.DeserializeObject<JiraSearchResults>(content) ?? new JiraSearchResults();
    }

    public async Task<List<JiraComment>> GetIssueCommentsAsync(string issueKey)
    {
        var content = await SendRequestAsync($"issue/{issueKey}/comment");
        var commentList = JsonConvert.DeserializeObject<JiraCommentList>(content);
        return commentList?.Comments ?? new List<JiraComment>();
    }

    public async Task<JiraWorklogList> GetIssueWorklogsAsync(string issueKey)
    {
        var content = await SendRequestAsync($"issue/{issueKey}/worklog");
        return JsonConvert.DeserializeObject<JiraWorklogList>(content) ?? new JiraWorklogList();
    }

    public async Task<List<JiraSprint>> GetSprintsAsync(int boardId)
    {
        var content = await SendAgileRequestAsync($"board/{boardId}/sprint");
        var result = JsonConvert.DeserializeObject<dynamic>(content);
        var sprintsJson = result?.values?.ToString() ?? "[]";
        return JsonConvert.DeserializeObject<List<JiraSprint>>(sprintsJson) ?? new List<JiraSprint>();
    }

    public async Task<List<JiraIssue>> GetSprintIssuesAsync(int sprintId)
    {
        var content = await SendAgileRequestAsync($"sprint/{sprintId}/issue");
        var result = JsonConvert.DeserializeObject<JiraSearchResults>(content);
        return result?.Issues ?? new List<JiraIssue>();
    }

    public async Task<List<JiraBoard>> GetBoardsAsync()
    {
        var content = await SendAgileRequestAsync("board");
        var result = JsonConvert.DeserializeObject<dynamic>(content);
        var boardsJson = result?.values?.ToString() ?? "[]";
        return JsonConvert.DeserializeObject<List<JiraBoard>>(boardsJson) ?? new List<JiraBoard>();
    }


    public async Task<List<JiraIssue>> GetIssuesByProjectAsync(string projectKey, int maxResults = 50)
    {
        var result = await SearchIssuesAsync($"project = {projectKey}", 0, maxResults);
        return result.Issues;
    }

    public async Task<List<JiraIssue>> GetIssuesByAssigneeAsync(string assignee, int maxResults = 50)
    {
        // Try with quotes first (for names with spaces), fall back to account ID format
        var jql = assignee.Contains("@") || assignee.Contains(" ") 
            ? $"assignee = \"{assignee}\""
            : $"assignee = {assignee}";
        var result = await SearchIssuesAsync(jql, 0, maxResults);
        return result.Issues;
    }

    public async Task<List<JiraIssue>> GetIssuesByStatusAsync(string status, int maxResults = 50)
    {
        var result = await SearchIssuesAsync($"status = \"{status}\"", 0, maxResults);
        return result.Issues;
    }

    public async Task<List<JiraUser>> SearchUsersAsync(string query, int maxResults = 50)
    {
        var url = $"user/search?query={Uri.EscapeDataString(query)}&maxResults={maxResults}";
        var content = await SendRequestAsync(url);
        return JsonConvert.DeserializeObject<List<JiraUser>>(content) ?? new List<JiraUser>();
    }

    public async Task<JiraUser?> GetUserAsync(string accountId)
    {
        var url = $"user?accountId={Uri.EscapeDataString(accountId)}";
        var content = await SendRequestAsync(url);
        return JsonConvert.DeserializeObject<JiraUser>(content);
    }

    public async Task<List<JiraUser>> GetAssignableUsersAsync(string projectKey, int maxResults = 50)
    {
        var url = $"user/assignable/search?project={Uri.EscapeDataString(projectKey)}&maxResults={maxResults}";
        var content = await SendRequestAsync(url);
        return JsonConvert.DeserializeObject<List<JiraUser>>(content) ?? new List<JiraUser>();
    }
}

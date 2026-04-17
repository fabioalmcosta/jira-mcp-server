using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace JiraMcpServer.Models;

public class JiraWorklog
{
    [JsonProperty("id")]
    public string Id { get; set; } = string.Empty;

    [JsonProperty("author")]
    public JiraUser? Author { get; set; }

    [JsonProperty("timeSpent")]
    public string TimeSpent { get; set; } = string.Empty;

    [JsonProperty("timeSpentSeconds")]
    public long TimeSpentSeconds { get; set; }

    [JsonProperty("created")]
    public DateTime Created { get; set; }

    [JsonProperty("updated")]
    public DateTime Updated { get; set; }

    [JsonProperty("started")]
    public DateTime Started { get; set; }

    // Comment comes from JIRA in Atlassian Document Format (ADF) in API v3
    private JToken? _commentRaw;

    [JsonProperty("comment")]
    private JToken? CommentRaw
    {
        get => _commentRaw;
        set
        {
            _commentRaw = value;
            Comment = AdfHelper.ExtractTextFromAdf(value);
        }
    }

    /// <summary>
    /// Plain text comment extracted from ADF format
    /// </summary>
    public string? Comment { get; private set; }
}

public class JiraWorklogList
{
    [JsonProperty("worklogs")]
    public List<JiraWorklog> Worklogs { get; set; } = new();
    
    [JsonProperty("total")]
    public int Total { get; set; }
}

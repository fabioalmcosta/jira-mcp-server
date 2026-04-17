using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace JiraMcpServer.Models;

public class JiraIssue
{
    [JsonProperty("id")]
    public string? Id { get; set; }
    
    [JsonProperty("key")]
    public string Key { get; set; } = string.Empty;
    
    [JsonProperty("fields")]
    public JiraIssueFields Fields { get; set; } = new();
}

public class JiraIssueFields
{
    [JsonProperty("summary")]
    public string Summary { get; set; } = string.Empty;
    
    // Description comes from JIRA in Atlassian Document Format (ADF) - a complex JSON object
    // We store it internally but don't serialize it back to the API consumer
    private JToken? _descriptionRaw;
    
    [JsonProperty("description")]
    private JToken? DescriptionRaw 
    { 
        get => _descriptionRaw;
        set
        {
            _descriptionRaw = value;
            // Extract plain text when the raw value is set
            Description = AdfHelper.ExtractTextFromAdf(value);
        }
    }
    
    /// <summary>
    /// Plain text description extracted from ADF format
    /// </summary>
    public string? Description { get; private set; }

    [JsonProperty("status")]
    public JiraStatus? Status { get; set; }

    [JsonProperty("assignee")]
    public JiraUser? Assignee { get; set; }

    [JsonProperty("reporter")]
    public JiraUser? Reporter { get; set; }

    [JsonProperty("priority")]
    public JiraPriority? Priority { get; set; }

    [JsonProperty("created")]
    public DateTime? Created { get; set; }

    [JsonProperty("updated")]
    public DateTime? Updated { get; set; }

    [JsonProperty("issuetype")]
    public JiraIssueType? IssueType { get; set; }

    [JsonProperty("project")]
    public JiraProject? Project { get; set; }

    [JsonProperty("timetracking")]
    public JiraTimeTracking? TimeTracking { get; set; }

    [JsonProperty("comment")]
    public JiraCommentList? Comments { get; set; }

    [JsonProperty("parent")]
    public JiraParentIssue? Parent { get; set; }

    [JsonProperty("labels")]
    public List<string>? Labels { get; set; }
}

public class JiraParentIssue
{
    [JsonProperty("key")]
    public string? Key { get; set; }
    
    [JsonProperty("fields")]
    public JiraParentFields? Fields { get; set; }
}

public class JiraParentFields
{
    [JsonProperty("summary")]
    public string? Summary { get; set; }
}

public class JiraStatus
{
    [JsonProperty("name")]
    public string Name { get; set; } = string.Empty;
    
    [JsonProperty("statusCategory")]
    public JiraStatusCategory? StatusCategory { get; set; }
}

public class JiraStatusCategory
{
    [JsonProperty("key")]
    public string Key { get; set; } = string.Empty;
    
    [JsonProperty("name")]
    public string Name { get; set; } = string.Empty;
}

public class JiraUser
{
    [JsonProperty("accountId")]
    public string AccountId { get; set; } = string.Empty;
    
    [JsonProperty("accountType")]
    public string? AccountType { get; set; }
    
    [JsonProperty("displayName")]
    public string DisplayName { get; set; } = string.Empty;
    
    [JsonProperty("emailAddress")]
    public string? EmailAddress { get; set; }
    
    [JsonProperty("avatarUrls")]
    public Dictionary<string, string>? AvatarUrls { get; set; }
    
    [JsonProperty("active")]
    public bool Active { get; set; } = true;
}

public class JiraPriority
{
    [JsonProperty("name")]
    public string Name { get; set; } = string.Empty;
}

public class JiraIssueType
{
    [JsonProperty("name")]
    public string Name { get; set; } = string.Empty;
}

public class JiraProject
{
    [JsonProperty("key")]
    public string Key { get; set; } = string.Empty;
    
    [JsonProperty("name")]
    public string Name { get; set; } = string.Empty;
}

public class JiraTimeTracking
{
    [JsonProperty("originalEstimate")]
    public string? OriginalEstimate { get; set; }
    
    [JsonProperty("remainingEstimate")]
    public string? RemainingEstimate { get; set; }
    
    [JsonProperty("timeSpent")]
    public string? TimeSpent { get; set; }
    
    [JsonProperty("originalEstimateSeconds")]
    public long? OriginalEstimateSeconds { get; set; }
    
    [JsonProperty("remainingEstimateSeconds")]
    public long? RemainingEstimateSeconds { get; set; }
    
    [JsonProperty("timeSpentSeconds")]
    public long? TimeSpentSeconds { get; set; }
}

public class JiraCommentList
{
    [JsonProperty("comments")]
    public List<JiraComment> Comments { get; set; } = new();
    
    [JsonProperty("total")]
    public int Total { get; set; }
}

public class JiraComment
{
    [JsonProperty("id")]
    public string Id { get; set; } = string.Empty;

    // Body comes from JIRA in Atlassian Document Format (ADF) - a complex JSON object
    private JToken? _bodyRaw;

    [JsonProperty("body")]
    private JToken? BodyRaw
    {
        get => _bodyRaw;
        set
        {
            _bodyRaw = value;
            Body = AdfHelper.ExtractTextFromAdf(value) ?? string.Empty;
        }
    }

    /// <summary>
    /// Plain text body extracted from ADF format
    /// </summary>
    public string Body { get; private set; } = string.Empty;

    [JsonProperty("author")]
    public JiraUser? Author { get; set; }

    [JsonProperty("created")]
    public DateTime Created { get; set; }

    [JsonProperty("updated")]
    public DateTime Updated { get; set; }
}

/// <summary>
/// Helper to extract plain text from Atlassian Document Format (ADF) JSON objects.
/// JIRA REST API v3 returns description, comment body, and worklog comment fields as ADF.
/// </summary>
internal static class AdfHelper
{
    /// <summary>
    /// Extracts plain text from an ADF token. Returns null if the token is null/empty,
    /// or the original string if it's already a plain string (API v2 format).
    /// </summary>
    public static string? ExtractTextFromAdf(JToken? adfToken)
    {
        if (adfToken == null || adfToken.Type == JTokenType.Null)
            return null;

        // If it's a string, return it directly (old format)
        if (adfToken.Type == JTokenType.String)
            return adfToken.ToString();

        try
        {
            var sb = new System.Text.StringBuilder();
            ExtractTextRecursive(adfToken, sb);
            var result = sb.ToString().Trim();
            return string.IsNullOrEmpty(result) ? null : result;
        }
        catch
        {
            return adfToken.ToString();
        }
    }

    private static void ExtractTextRecursive(JToken token, System.Text.StringBuilder sb)
    {
        if (token is JObject obj)
        {
            // Extract text from "text" property
            if (obj.TryGetValue("text", out var textToken))
            {
                sb.Append(textToken.ToString());
            }

            // Check for paragraph type and add newline
            if (obj.TryGetValue("type", out var typeToken) && typeToken.ToString() == "paragraph")
            {
                if (sb.Length > 0) sb.AppendLine();
            }

            // Recursively process "content" array
            if (obj.TryGetValue("content", out var contentToken) && contentToken is JArray contentArray)
            {
                foreach (var item in contentArray)
                {
                    ExtractTextRecursive(item, sb);
                }
            }
        }
        else if (token is JArray arr)
        {
            foreach (var item in arr)
            {
                ExtractTextRecursive(item, sb);
            }
        }
    }
}

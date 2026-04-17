using Newtonsoft.Json;

namespace JiraMcpServer.Models;

public class JiraSearchResults
{
    [JsonProperty("issues")]
    public List<JiraIssue> Issues { get; set; } = new();
    
    [JsonProperty("total")]
    public int Total { get; set; }
    
    [JsonProperty("startAt")]
    public int StartAt { get; set; }
    
    [JsonProperty("maxResults")]
    public int MaxResults { get; set; }
}

using Newtonsoft.Json;

namespace JiraMcpServer.Models;

public class JiraSprint
{
    [JsonProperty("id")]
    public int Id { get; set; }
    
    [JsonProperty("name")]
    public string Name { get; set; } = string.Empty;
    
    [JsonProperty("state")]
    public string State { get; set; } = string.Empty;
    
    [JsonProperty("startDate")]
    public DateTime? StartDate { get; set; }
    
    [JsonProperty("endDate")]
    public DateTime? EndDate { get; set; }
    
    [JsonProperty("completeDate")]
    public DateTime? CompleteDate { get; set; }
    
    [JsonProperty("goal")]
    public string? Goal { get; set; }
}

public class JiraBoard
{
    [JsonProperty("id")]
    public int Id { get; set; }
    
    [JsonProperty("name")]
    public string Name { get; set; } = string.Empty;
    
    [JsonProperty("type")]
    public string Type { get; set; } = string.Empty;
}

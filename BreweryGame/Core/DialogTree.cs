using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace BreweryGame.Core;

public class DialogResponse
{
    [JsonPropertyName("text")]
    public string Text { get; set; } = "";

    [JsonPropertyName("next")]
    public string Next { get; set; } = "";
}

public class DialogNode
{
    [JsonPropertyName("text")]
    public string Text { get; set; } = "";

    [JsonPropertyName("responses")]
    public List<DialogResponse> Responses { get; set; } = new();

    [JsonPropertyName("ending")]
    public string? Ending { get; set; }  // null = not ending, "positive"/"neutral"/"negative"
}

public class DialogTree
{
    [JsonPropertyName("npc_id")]
    public string NpcId { get; set; } = "";

    [JsonPropertyName("nodes")]
    public Dictionary<string, DialogNode> Nodes { get; set; } = new();
}
